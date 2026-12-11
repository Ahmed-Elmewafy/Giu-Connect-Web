using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;
using Giu_Connect_Web.Services;

namespace Giu_Connect_Web.Controllers
{
    // Shared base for every signed-in page. It knows who is signed in and which roles they have,
    // and it calls the Milestone 2 stored procedures and functions.
    public abstract class PortalController : Controller
    {
        protected readonly GiuConnectContext _context;

        protected PortalController(GiuConnectContext context)
        {
            _context = context;
        }

        private Lookups? _lookups;

        // Read-only lists for the drop-down lists in forms
        protected Lookups Lists => _lookups ??= new Lookups(_context);

        protected int? CurrentPersonId => HttpContext.Session.GetInt32("PersonId");

        protected bool HasRole(string role) =>
            (HttpContext.Session.GetString("Roles") ?? "").Split(',').Contains(role);

        protected bool IsAdmin() => HasRole("SystemAdmin");

        // Sends a user who is not signed in, or who does not have the role, back to the right page.
        protected IActionResult? Deny(string role)
        {
            if (CurrentPersonId == null) return RedirectToAction("Login", "Account");
            if (HasRole(role)) return null;
            TempData["Error"] = "You do not have access to that page. Choose one of the options on your dashboard.";
            return RedirectToAction("Index", "Home");
        }

        // Runs a SELECT against a Milestone 2 function and returns its rows.
        protected async Task<DataTable> QueryAsync(string sql, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            var conn = (SqlConnection)_context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open) await conn.OpenAsync();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddRange(parameters);
            using var reader = await cmd.ExecuteReaderAsync();
            dt.Load(reader);
            return dt;
        }

        // Same as QueryAsync, but a database error becomes a message for the page instead of a crash.
        protected async Task<(DataTable? table, string? error)> TryQueryAsync(string sql, string failurePrefix, params SqlParameter[] parameters)
        {
            try
            {
                return (await QueryAsync(sql, parameters), null);
            }
            catch (Exception ex)
            {
                var reason = (ex as SqlException ?? ex.InnerException as SqlException)?.Message ?? ex.Message;
                return (null, $"{failurePrefix}: {reason}");
            }
        }

        // Words the Milestone 2 procedures use in their PRINT messages when something went wrong.
        private static readonly string[] FailureWords =
        {
            "error", "fail", "not exist", "doesnt exist", "not found", "invalid", "already", "cannot", "can only",
            "must", "not eligible", "not belong", "not active", "not open", "not yet", "reached", "earlier than",
            "no agenda items", "is not a", "is not company", "not offered by", "no notification sent"
        };

        // Calls a Milestone 2 stored procedure by name. The parameter list is read from the database
        // (DeriveParameters), so values are bound to the procedure's real parameters by name, OUTPUT
        // parameters are supplied, and any confirmation message (PRINT, SELECT or OUTPUT) is returned.
        // On failure the procedure's own message is shown to the user instead of crashing the page.
        protected async Task<(bool ok, string? message)> CallProcedureAsync(string procedure, string failurePrefix,
            params (string name, object? value)[] values)
        {
            static string Norm(string n) => n.TrimStart('@').Replace("_", "").ToLowerInvariant();

            try
            {
                var conn = (SqlConnection)_context.Database.GetDbConnection();
                if (conn.State != ConnectionState.Open) await conn.OpenAsync();

                var messages = new List<string>();
                SqlInfoMessageEventHandler onInfo = (_, e) => messages.Add(e.Message);
                conn.InfoMessage += onInfo;
                try
                {
                    using var cmd = new SqlCommand(procedure, conn) { CommandType = CommandType.StoredProcedure };
                    SqlCommandBuilder.DeriveParameters(cmd);

                    var inputs = cmd.Parameters.Cast<SqlParameter>()
                        .Where(p => p.Direction == ParameterDirection.Input || p.Direction == ParameterDirection.InputOutput)
                        .ToList();
                    bool allNamesMatch = values.All(v => inputs.Any(p => Norm(p.ParameterName) == Norm(v.name)));

                    for (int i = 0; i < inputs.Count; i++)
                    {
                        object? value = null;
                        if (allNamesMatch)
                            value = values.FirstOrDefault(v => Norm(v.name) == Norm(inputs[i].ParameterName)).value;
                        else if (i < values.Length)
                            value = values[i].value;
                        inputs[i].Value = value ?? DBNull.Value;
                    }

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        do
                        {
                            while (await reader.ReadAsync())
                            {
                                if (reader.FieldCount > 0 && !reader.IsDBNull(0))
                                    messages.Add($"({reader.GetName(0).Replace('_', ' ')}: {reader.GetValue(0)})");
                            }
                        } while (await reader.NextResultAsync());
                    }

                    foreach (SqlParameter p in cmd.Parameters)
                    {
                        if ((p.Direction == ParameterDirection.Output || p.Direction == ParameterDirection.InputOutput) && p.Value != DBNull.Value)
                            messages.Add($"({p.ParameterName.TrimStart('@').Replace('_', ' ')}: {p.Value})");
                    }
                }
                finally
                {
                    conn.InfoMessage -= onInfo;
                }

                var text = string.Join(" ", messages.Where(m => !string.IsNullOrWhiteSpace(m)));
                // The procedures report problems with PRINT instead of RAISERROR. A message counts as a
                // failure when it mentions an error or a failed check and does not report success.
                bool reportsSuccess = text.Contains("success", StringComparison.OrdinalIgnoreCase) &&
                                      !text.Contains("error", StringComparison.OrdinalIgnoreCase);
                if (!reportsSuccess && FailureWords.Any(w => text.Contains(w, StringComparison.OrdinalIgnoreCase)))
                {
                    TempData["Error"] = $"{failurePrefix}: {text}";
                    return (false, text);
                }
                return (true, string.IsNullOrWhiteSpace(text) ? null : text);
            }
            catch (Exception ex)
            {
                var sqlError = ex as SqlException ?? ex.InnerException as SqlException;
                var reason = sqlError?.Message ?? ex.Message;
                TempData["Error"] = $"{failurePrefix}: {reason} Please check the entered values and try again.";
                return (false, reason);
            }
        }

        // Calls a procedure and shows its confirmation on success (its failure message is shown by CallProcedureAsync).
        protected async Task<bool> RunAsync(string procedure, string failurePrefix, string successText,
            params (string name, object? value)[] values)
        {
            if (await CallProcedureAsync(procedure, failurePrefix, values) is (true, var message))
            {
                Succeed(successText, message);
                return true;
            }
            return false;
        }

        // Reads the single value returned by a Milestone 2 scalar function (for example GetRemainingCapacity).
        protected async Task<(object? value, string? error)> TryScalarAsync(string sql, string failurePrefix, params SqlParameter[] parameters)
        {
            var (table, error) = await TryQueryAsync(sql, failurePrefix, parameters);
            if (table == null) return (null, error);
            return (table.Rows.Count > 0 && table.Columns.Count > 0 && table.Rows[0][0] != DBNull.Value ? table.Rows[0][0] : null, null);
        }

        // Empty text boxes are sent to the procedures as NULL.
        protected static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        // Shows the procedure's own confirmation (its PRINT message) when it has one.
        protected void Succeed(string fallback, string? procedureMessage) =>
            TempData["Success"] = string.IsNullOrWhiteSpace(procedureMessage) ? fallback : procedureMessage;

        protected void Fail(string message) => TempData["Error"] = message;

        // Some Milestone 2 functions do not return the row's ID. When the ID column is missing, this adds
        // a hidden "__id" column filled by the given lookup so the page can still link to the row.
        protected static void EnsureIdColumn(DataTable table, string idColumn, Func<DataRow, int?> lookup)
        {
            if (!table.Columns.Contains("__id")) table.Columns.Add("__id", typeof(int));
            foreach (DataRow row in table.Rows)
            {
                int? id = table.Columns.Contains(idColumn) && row[idColumn] is int direct ? direct : lookup(row);
                row["__id"] = id.HasValue ? id.Value : DBNull.Value;
            }
        }
    }
}

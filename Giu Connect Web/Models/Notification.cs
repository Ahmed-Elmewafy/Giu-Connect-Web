using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class Notification
{
    public int NotifId { get; set; }

    public string Message { get; set; } = null!;

    public DateTime Timestamp { get; set; }

    public string Category { get; set; } = null!;

    public string Urgency { get; set; } = null!;

    public bool ReadStatus { get; set; }

    public int RecipientId { get; set; }

    public virtual Person Recipient { get; set; } = null!;
}

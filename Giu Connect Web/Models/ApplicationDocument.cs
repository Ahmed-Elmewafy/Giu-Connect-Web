using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class ApplicationDocument
{
    public int AppId { get; set; }

    public string DocType { get; set; } = null!;

    public string FileRef { get; set; } = null!;

    public DateOnly UploadDate { get; set; }

    public virtual Application App { get; set; } = null!;
}

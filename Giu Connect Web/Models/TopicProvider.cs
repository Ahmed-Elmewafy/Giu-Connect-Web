using System;
using System.Collections.Generic;

namespace Giu_Connect_Web.Models;

public partial class TopicProvider
{
    public int PersonId { get; set; }

    public virtual Person Person { get; set; } = null!;

    public virtual ICollection<ThesisTopic> ThesisTopics { get; set; } = new List<ThesisTopic>();
}

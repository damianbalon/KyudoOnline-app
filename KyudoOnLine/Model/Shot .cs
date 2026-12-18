using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KyudoOnLine.Model
{
    [Table("shot")]
    public class Shot : BaseModel
    {
        [PrimaryKey("id", false)]
        public string Id { get; set; } = string.Empty;

        [Column("training_session_id")]
        public string TrainingSessionId { get; set; } = string.Empty;

        [Column("profile_id")]
        public string ProfileId { get; set; } = string.Empty;

        [Column("xaxis")]
        public int XAxis { get; set; }

        [Column("yaxis")]
        public int YAxis { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}

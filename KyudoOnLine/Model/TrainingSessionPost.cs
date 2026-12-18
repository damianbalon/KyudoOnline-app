using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace KyudoOnLine.Model
{
    [Table("trainingsession")]
    public class TrainingSessionPost : BaseModel
    {
        [PrimaryKey("id", false)]
        public string Id { get; set; } = string.Empty;

        [Column("profile_id")]
        public string? ProfileId { get; set; }

        [Column("club_id")]
        public string? ClubId { get; set; }

        [Column("where_text")]
        public string Where { get; set; } = string.Empty;

        [Column("start_time")]
        public TimeSpan StartTime { get; set; }

        [Column("end_time")]
        public TimeSpan EndTime { get; set; }

        [Column("rating")]
        public int Rating { get; set; }

        [Column("date")]
        public DateTime Date { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonIgnore]
        [Supabase.Postgrest.Attributes.Reference(typeof(Shot))]
        public List<Shot> Shots { get; set; } = new();
    }
}

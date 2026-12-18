using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using System;

namespace KyudoOnLine.Model
{
    [Table("club_trainers")]
    public class ClubTrainer : BaseModel
    {
        [Column("club_id")]
        public string ClubId { get; set; } = string.Empty;

        [Column("trainer_id")]
        public string TrainerId { get; set; } = string.Empty;

        [Column("created_at")]
        public DateTime? CreatedAt { get; set; }
    }
}


using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace KyudoOnLine.Model
{
    [Table("hasetsuevaluation")]
    public class HasetsuEvaluation : BaseModel
    {
        [PrimaryKey("id")]
        public string Id { get; set; }

        [Column("training_session_id")]
        public string TrainingSessionId { get; set; }

        [Column("profile_id")]
        public string ProfileId { get; set; }

        [Column("evaluations")]
        public Dictionary<string, EvaluationItem> Evaluations { get; set; } = new();

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; }
    }

    public class EvaluationItem
    {
        public string Name { get; set; } = string.Empty; // np. "Ashibumi"
        public string Grade { get; set; } = "C"; // "E","D","C","B","A"
        public string Note { get; set; } = string.Empty;
    }
}

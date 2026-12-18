using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace KyudoOnLine.Model
{
    [Table("profile")]
    public class Profile : BaseModel
    {
        [PrimaryKey("id", false)]
        public string Id { get; set; } = string.Empty;

        [Column("club_id")]
        public string? Club_id { get; set; }

        [Column("name")]
        public string Name { get; set; } = string.Empty;

        [Column("rank")]
        public int? Rank { get; set; }

        [Column("description")]
        public string? Description { get; set; } = string.Empty;

        [Column("avatar_url")]
        public string? AvatarUrl { get; set; }
    }
}

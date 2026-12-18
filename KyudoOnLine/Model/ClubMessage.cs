using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using System;

namespace KyudoOnLine.Model
{
    [Table("clubmessages")]
    public class ClubMessage : BaseModel
    {
        [PrimaryKey("id", false)]
        public string Id { get; set; } = string.Empty;

        [Column("club_id")]
        public string ClubId { get; set; } = string.Empty;

        [Column("author_id")]
        public string AuthorId { get; set; } = string.Empty;

        [Column("message")]
        public string Message { get; set; } = string.Empty;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}

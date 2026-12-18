using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KyudoOnLine.Model
{
    [Table("club")]
    public class Club : BaseModel
    {
        [PrimaryKey("id", false)]
        public string Id { get; set; } = string.Empty;

        [Column("name")]
        public string Name { get; set; }

        [Column("admin_id")]
        public string AdminId { get; set; } 

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}

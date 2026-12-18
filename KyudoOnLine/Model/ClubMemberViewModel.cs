using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KyudoOnLine.Model
{
    public class ClubMemberViewModel
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public Color BorderColor { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsTrainer { get; set; }
        public bool IsMoreOptionsVisible { get; set; }
    }

}

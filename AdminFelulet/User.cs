using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AdminFelulet
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }

        // UI segédproperty-k
        public string BanButtonText { get; set; }
        public string BanButtonColor { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PickMeUp.Shared.Models
{
    public class PassengerOnRoute
    {
        public int HitchhikerUserId { get; set; }
        public string FullName { get; set; } = "";
        public string? Origin { get; set; }
        public string? Destination { get; set; }
        public double Rating { get; set; }
        // null = not decided yet, true = Showed, false = No-Show
        public bool? ShowStatus { get; set; } = null;
    }
}

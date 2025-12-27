using Recipes.View.Windows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Recipes.Models
{
    public class Timers
    {
        public int Id { get; set; }
        public TimerWindow Window { get; set; }
        public string CurrentTime { get; set; }
        public bool IsRunning { get; set; }
        public bool IsActive { get; set; }
        public string TimerName { get; set; }
    }
}

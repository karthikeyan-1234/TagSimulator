using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TagSimulator.Models
{
    public class CustomTag
    {
        public string Name { get; set; } = "";
        public string NodeId { get; set; } = "";
        public string Expression { get; set; } = "0";
        public int UpdateRateMs { get; set; } = 1000;
        public object CurrentValue { get; set; }
    }
}

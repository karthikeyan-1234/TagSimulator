using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TagSimulator.Models
{
    public class TagConfiguration
    {
        public int RowIndex { get; set; }
        public string TagName { get; set; }
        public string DataType { get; set; }
        public string LowValue { get; set; }
        public string HighValue { get; set; }
        public int Interval { get; set; }
        public string Function { get; set; }
        public object State { get; set; }
    }
}

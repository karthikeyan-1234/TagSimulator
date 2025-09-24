using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TagSimulator.Functionality
{
    [AttributeUsage(AttributeTargets.Method)]
    public class SimulationFunctionAttribute : Attribute { }
}

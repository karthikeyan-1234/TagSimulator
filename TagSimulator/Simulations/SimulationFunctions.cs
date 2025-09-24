using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TagSimulator.Functionality;
using TagSimulator.Models;

namespace TagSimulator.Simulations
{
    public class SimulationFunctions
    {
        private readonly Random _random = new Random();


        [SimulationFunction]
        public object SimulateRandom(TagConfiguration config)
        {
            switch (config.DataType.ToLower())
            {
                case "int":
                    int.TryParse(config.LowValue, out int lowInt);
                    int.TryParse(config.HighValue, out int highInt);
                    return _random.Next(lowInt, highInt + 1);
                case "double":
                    double.TryParse(config.LowValue, out double lowDouble);
                    double.TryParse(config.HighValue, out double highDouble);
                    return Math.Round(lowDouble + (_random.NextDouble() * (highDouble - lowDouble)), 2);
                case "bool":
                    return _random.Next(0, 2) == 1;
                default:
                    return "N/A";
            }
        }

        [SimulationFunction]
        public object SimulateSineWave(TagConfiguration config)
        {
            double.TryParse(config.LowValue, out double low);
            double.TryParse(config.HighValue, out double high);
            double timeStep = Convert.ToDouble(config.State);

            double amplitude = (high - low) / 2;
            double midPoint = low + amplitude;
            double value = midPoint + amplitude * Math.Sin(timeStep);

            timeStep += 0.1; // Increment the time step for the next value
            config.State = timeStep; // Save the state

            return config.DataType.ToLower() == "int" ? (int)Math.Round(value) : Math.Round(value, 2);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace masSystem
{
    public class Client
    {
        public double AmountPurchases { get; set; }
        public double orderProcessingSecond { get; set; }
        public double patienceSecond {  get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly StartServiceTime { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace masSystem
{
    public class BoxOffice
    {
        public int Id { get; set; }
        public List<Client> Queue {  get; set; }
        public List<Client> ClientServed { get; set; }
        public List<Client> ClientNotServed { get; set; }


        public double GetEarnedMoney()
        {
            return ClientServed?.Sum(c => c.AmountPurchases) ?? 0;
        }

        public double GetLostMoney()
        {
            return ClientNotServed?.Sum(c => c.AmountPurchases) ?? 0;
        }
    }
}

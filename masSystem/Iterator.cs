using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace masSystem
{
    public class Iterator
    {
        public List<Client> _allClients;
        public List<BoxOffice> _allBoxOffice;
        public TimeSpan TimeShift = new TimeSpan(0, 0, 0);
        public TimeOnly OpeningTime = new TimeOnly(8,0);
        public TimeOnly ClosedTime = new TimeOnly(17, 0);
        public TimeOnly CurrentTime;

        public Iterator(int clientCount, int boxOfficeCount)
        {
            _allBoxOffice = GenerateBoxOffices(boxOfficeCount);
            _allClients = GenerateClients(clientCount);
            CurrentTime = OpeningTime;
        }

        public void Start()
        {
            if (CurrentTime == null)
            {
                CurrentTime = OpeningTime;
            }

            //while (CurrentTime < ClosedTime) // если отменяем всю очередь по закрытию магазина
            while (_allClients.Count != 0 || _allBoxOffice.Any(b => b.Queue != null && b.Queue.Any()))
            {

                CurrentTime = CurrentTime.Add(TimeShift);

                // новые посетители распределяются по кассам
                List<Client> newClients = _allClients.Where(c => c.StartTime == CurrentTime).ToList();
                foreach (Client client in newClients)
                {
                    var bestBoxOffice = _allBoxOffice
                        .Where(b => b.Queue != null)
                        .OrderBy(b => b.Queue.Sum(c => c.orderProcessingSecond))
                        .FirstOrDefault();

                    if (bestBoxOffice != null)
                    {
                        client.StartServiceTime = CurrentTime;
                        bestBoxOffice.Queue.Add(client);
                    }
                    _allClients.Remove(client);
                }

                // обслужанные посетители уходят и приходит новый на кассу
                var finishedBoxOffices = _allBoxOffice
                    .Where(b => b.Queue != null && b.Queue.Any()) 
                    .Where(b =>
                    {
                        var c = b.Queue.First();
                        var finishTime = c.StartServiceTime.Add(TimeSpan.FromSeconds(c.orderProcessingSecond));
                        return finishTime == CurrentTime;
                    }).ToList();

                foreach (BoxOffice boxOffice in finishedBoxOffices)
                {
                    Client clientWhoCompletedPurchase = PopFirst(boxOffice.Queue);
                    boxOffice.ClientServed.Add(clientWhoCompletedPurchase);
                    var first = boxOffice.Queue?.FirstOrDefault();
                    if (first != null)
                    {
                        first.StartServiceTime = CurrentTime;
                    }
                }
                // устав ждать посетитель уходит из очереди

                var overdueBoxOffices = _allBoxOffice
                    .Where(b => b.Queue != null && b.Queue.Count > 1) 
                    .Where(b =>
                        b.Queue
                         .Skip(1)    
                         .Any(c => c.StartTime.Add(TimeSpan.FromSeconds(c.patienceSecond)) == CurrentTime)).ToList();

                foreach (BoxOffice boxOffice in overdueBoxOffices)
                {
                    var overdueClients = boxOffice.Queue
                        .Skip(1) 
                        .Where(c => c.StartTime.Add(TimeSpan.FromSeconds(c.patienceSecond)) == CurrentTime).ToList();

                    foreach (var client in overdueClients)
                    {
                        boxOffice.Queue.Remove(client);

                        boxOffice.ClientNotServed.Add(client);
                    }
                }

                EventListener();
            }
            Console.WriteLine(1);
            PrintBoxOfficeReport(_allBoxOffice);

        }



        public void EventListener()
        {
            // приход нового проекта 
            var minArrivalOfNewClientTime = GetNextClientArrivalTime();

            // клиент закончил покупки
            var minMaintenanceTime = _allBoxOffice.Where(b => b.Queue != null && b.Queue.Any()).Select(b =>
                {
                    var firstClient = b.Queue.First();
                    return firstClient.StartServiceTime.Add(TimeSpan.FromSeconds(firstClient.orderProcessingSecond));
                })
                .DefaultIfEmpty(ClosedTime)
                .Min().ToTimeSpan() - CurrentTime.ToTimeSpan();

            // у клиента кончилось терпение
            var minPatienceTime = _allBoxOffice
                .Where(b => b.Queue != null && b.Queue.Count > 1)   
                .SelectMany(b => b.Queue.Skip(1))                  
                .Select(c => c.StartTime.Add(TimeSpan.FromSeconds(c.patienceSecond)))
                .DefaultIfEmpty(ClosedTime)             
                .Min().ToTimeSpan() - CurrentTime.ToTimeSpan();

            var times = new[] { minArrivalOfNewClientTime, minMaintenanceTime, minPatienceTime };

            var positiveTimes = times.Where(t => t > TimeSpan.Zero);

            TimeShift = positiveTimes.Any()
                ? positiveTimes.Min()
                : TimeSpan.Zero;

        }

        public TimeSpan GetNextClientArrivalTime()
        {
            Client? earliestClient = _allClients.OrderBy(c => c.StartTime).FirstOrDefault();
            if (earliestClient == null)
            {
                return ClosedTime.ToTimeSpan();
            }
            return earliestClient.StartTime.ToTimeSpan() - CurrentTime.ToTimeSpan();
        }

        public List<BoxOffice> GenerateBoxOffices(int count)
        {
            var boxOffices = new List<BoxOffice>();

            for (int i = 1; i <= count; i++)
            {
                boxOffices.Add(new BoxOffice
                {
                    Id = i,
                    Queue = new List<Client>(),
                    ClientServed = new List<Client>(),
                    ClientNotServed = new List<Client>()
                });
            }

            return boxOffices;
        }

        public List<Client> GenerateClients(int count)
        {
            var random = new Random();
            var clients = new List<Client>();

            int totalSeconds = (int)(ClosedTime.ToTimeSpan() - OpeningTime.ToTimeSpan()).TotalSeconds;

            for (int i = 0; i < count; i++)
            {
                double x = random.NextDouble();

                double weight = Math.Sin(x * Math.PI);

                int secondsOffset = (int)(weight * totalSeconds);

                TimeOnly startTime = OpeningTime.Add(TimeSpan.FromSeconds(secondsOffset));

                double amount = random.Next(50, 5001);              
                double processing = Math.Clamp(amount / 50.0, 5, 120); 
                double patience = random.Next(30, 361);                

                clients.Add(new Client
                {
                    AmountPurchases = amount,
                    orderProcessingSecond = processing,
                    patienceSecond = patience,
                    StartTime = startTime
                });
            }

            return clients;
        }

        public Client PopFirst(List<Client> list)
        {
            if (list == null || list.Count == 0)
                return null;

            var first = list[0];
            list.RemoveAt(0);
            return first;
        }

        public void PrintBoxOfficeReport(List<BoxOffice> allBoxOffices)
        {
            Console.WriteLine("--------------------------------------------------------------------------------------");
            Console.WriteLine("| ID | Served Count | NotServed Count |   Earned Money   |     Lost Money     |");
            Console.WriteLine("--------------------------------------------------------------------------------------");

            int totalServed = 0;
            int totalNotServed = 0;
            double totalEarned = 0;
            double totalLost = 0;

            foreach (var b in allBoxOffices)
            {
                int served = b.ClientServed?.Count ?? 0;
                int notServed = b.ClientNotServed?.Count ?? 0;
                double earned = b.GetEarnedMoney();
                double lost = b.GetLostMoney();

                totalServed += served;
                totalNotServed += notServed;
                totalEarned += earned;
                totalLost += lost;

                Console.WriteLine(
                    $"| {b.Id,2} | {served,12} | {notServed,15} | {earned,15:F2} | {lost,17:F2} |"
                );
            }

            Console.WriteLine("--------------------------------------------------------------------------------------");
            Console.WriteLine(
                $"|TOTAL| {totalServed,10} | {totalNotServed,15} | {totalEarned,15:F2} | {totalLost,17:F2} |"
            );
            Console.WriteLine("--------------------------------------------------------------------------------------");
        }
    }
}

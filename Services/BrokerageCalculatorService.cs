namespace JayMatajiGroups.Services
{
    public class BrokerageCalculation
    {
        public decimal DealAmount { get; set; }
        public decimal BrokeragePercent { get; set; }
        public decimal TotalBrokerage { get; set; }
        public decimal BuyerPays { get; set; }
        public decimal SellerPays { get; set; }
        public decimal CompanyCommission { get; set; }
        public decimal TotalBrokerCommissions { get; set; }
        public List<BrokerCommission> BrokerCommissions { get; set; } = new();
    }

    public class BrokerCommission
    {
        public int BrokerId { get; set; }
        public string BrokerName { get; set; } = "";
        public string ChainSide { get; set; } = "";
        public string CommissionType { get; set; } = "Percentage";
        public decimal CommissionValue { get; set; }
        public decimal CommissionAmount { get; set; }
    }

    public class BrokerageCalculatorService
    {
        /// <summary>
        /// Calculates full brokerage distribution without double-counting.
        /// Company commission = Total Brokerage minus sum of all broker commissions.
        /// </summary>
        public BrokerageCalculation Calculate(
            decimal dealAmount,
            decimal brokeragePercent,
            string whoPaysBrokerage,
            List<(int BrokerId, string Name, string Side, string CommType, decimal CommValue)> customerBrokers,
            List<(int BrokerId, string Name, string Side, string CommType, decimal CommValue)> propertyBrokers)
        {
            var calc = new BrokerageCalculation
            {
                DealAmount = dealAmount,
                BrokeragePercent = brokeragePercent,
                TotalBrokerage = Math.Round(dealAmount * brokeragePercent / 100, 2)
            };

            switch (whoPaysBrokerage.ToLower())
            {
                case "buyer":
                    calc.BuyerPays = calc.TotalBrokerage;
                    break;
                case "seller":
                    calc.SellerPays = calc.TotalBrokerage;
                    break;
                case "both":
                    calc.BuyerPays = Math.Round(calc.TotalBrokerage / 2, 2);
                    calc.SellerPays = calc.TotalBrokerage - calc.BuyerPays;
                    break;
            }

            decimal totalBrokerCut = 0;

            void AddBrokers(List<(int Id, string Name, string Side, string Type, decimal Val)> brokers)
            {
                foreach (var b in brokers)
                {
                    decimal amount = b.Type.ToLower() == "fixed"
                        ? b.Val
                        : Math.Round(calc.TotalBrokerage * b.Val / 100, 2);

                    calc.BrokerCommissions.Add(new BrokerCommission
                    {
                        BrokerId = b.Id,
                        BrokerName = b.Name,
                        ChainSide = b.Side,
                        CommissionType = b.Type,
                        CommissionValue = b.Val,
                        CommissionAmount = amount
                    });
                    totalBrokerCut += amount;
                }
            }

            AddBrokers(customerBrokers);
            AddBrokers(propertyBrokers);

            calc.TotalBrokerCommissions = totalBrokerCut;
            calc.CompanyCommission = Math.Max(0, calc.TotalBrokerage - totalBrokerCut);

            return calc;
        }
    }
}

namespace HrustVectorDemo
{
    public enum Phase
    {
        Note,
        Recipe,
        Sterilize,
        Wash,
        Cut,
        Pack,
        Pour,
        Warm,
        Seal,
        Cool,
        Give,
        Receipt,
        Summary
    }

    public sealed class DemoShift
    {
        readonly Order[] orders;
        int index;
        public Phase Stage { get; private set; } = Phase.Note;
        public Order Ticket => orders[index];
        public int Number => index + 1;
        public int Count => orders.Length;
        public int Day { get; private set; } = 1;
        public int Coins { get; private set; }

        public int DayPay { get; private set; }

        public int Reputation { get; private set; }

        public int Stock { get; private set; } = 1;
        public bool Rack { get; private set; }

        public bool CrateReturned { get; private set; }

        public bool Pepper { get; private set; }

        public int Salt { get; private set; }

        public int Packed { get; private set; }

        public bool SealOK { get; private set; }

        public bool TasteOK => Pepper == Ticket.wantsPepper;
        public string Liquid { get; private set; }

        public bool LiquidOK => Liquid == Ticket.liquid;
        public bool SaltOK => Salt >= Ticket.saltMin && Salt <= Ticket.saltMax;
        public int Score => (TasteOK ? 1 : 0) + (SaltOK && LiquidOK ? 1 : 0) + (SealOK ? 1 : 0);
        public int Pay
        {
            get
            {
                if (Score == 3)
                    return Ticket.fee;
                if (Score == 2)
                    return Ticket.fee * 3 / 4;
                return Ticket.fee / 2;
            }
        }

        public int RepGain => System.Math.Max(0, Score - 1);
        public DemoShift(Order[] data)
        {
            orders = data;
        }

        public void Accept()
        {
            if (Stage == Phase.Note)
                Stage = Phase.Recipe;
        }

        public void Choose(bool spicy)
        {
            if (Stage != Phase.Recipe || (spicy && Stock <= 0))
                return;
            Pepper = spicy;
            if (spicy)
                Stock--;
            Stage = Phase.Sterilize;
        }

        public void Infusion()
        {
            if (Stage == Phase.Recipe && Rack && Coins >= 2)
            {
                Coins -= 2;
                Pepper = true;
                Stage = Phase.Sterilize;
            }
        }

        public void Sterilized()
        {
            if (Stage == Phase.Sterilize)
                Stage = Phase.Wash;
        }

        public void Washed()
        {
            if (Stage == Phase.Wash)
                Stage = Phase.Cut;
        }

        public void Cut()
        {
            if (Stage == Phase.Cut)
                Stage = Phase.Pack;
        }

        public void Pack()
        {
            if (Stage != Phase.Pack)
                return;
            Packed++;
            if (Packed == 3)
                Stage = Phase.Pour;
        }

        public void Pour(int amount, string liquid)
        {
            if (Stage != Phase.Pour || amount < 0 || amount > 100)
                return;
            Salt = amount;
            Liquid = liquid;
            Stage = Phase.Warm;
        }

        public void Warmed()
        {
            if (Stage == Phase.Warm)
                Stage = Phase.Seal;
        }

        public void Seal(bool ok)
        {
            if (Stage == Phase.Seal)
            {
                SealOK = ok;
                Stage = Phase.Cool;
            }
        }

        public void ReturnCrate()
        {
            if (Stage == Phase.Cool && !CrateReturned && Number == 1 && !orders[index].deliveryLate)
            {
                Coins++;
                CrateReturned = true;
            }
        }

        public void Cooled()
        {
            if (Stage == Phase.Cool)
                Stage = Phase.Give;
        }

        public void Give()
        {
            // чтобы не заплатить два раза
            if (Stage != Phase.Give)
                return;
            Coins += Pay;
            DayPay += Pay;
            Reputation += RepGain;
            Stage = Phase.Receipt;
        }

        public void Next()
        {
            if (Stage != Phase.Receipt)
                return;
            if (Number == Count)
            {
                Stage = Phase.Summary;
                return;
            }

            index++;
            // перец к следующей записке
            if (!Ticket.deliveryLate)
                Stock++;
            ResetJar();
        }

        public void Upgrade()
        {
            if (Stage != Phase.Summary || Coins < 6 || Rack)
                return;
            Coins -= 6;
            Rack = true;
        }

        public void NewDay()
        {
            if (Stage != Phase.Summary)
                return;
            index = 0;
            Day++;
            DayPay = 0;
            Stock = Rack ? 2 : 1;
            CrateReturned = false;
            ResetJar();
        }

        void ResetJar()
        {
            Pepper = false;
            Salt = 0;
            SealOK = false;
            Packed = 0;
            Stage = Phase.Note;
        }
    }
}

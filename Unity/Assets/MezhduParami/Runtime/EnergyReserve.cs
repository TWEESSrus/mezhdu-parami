using System;

namespace MezhduParami
{
    [Serializable]
    internal sealed class EnergyReserve
    {
        public const int Full = 100;
        public const int MaximumRests = 2;
        public const int DrinkEnergy = 30;
        public const int DrinkCrashEnergy = 5;
        public const int DrinkCrashFatigue = 5;
        private const int FatigueFromRoutine = 25;
        private const int MaximumFatigue = 70;
        private const int ActionsBeforeRest = 3;
        private const int ActionsBeforeSleep = 6;

        [UnityEngine.SerializeField] private int actionsSinceRest;
        [UnityEngine.SerializeField] private int actionsSinceSleep;
        [UnityEngine.SerializeField] private int drinkFatigue;
        [UnityEngine.SerializeField] private float decayTime;

        public int Current = 80;
        public int Bonus;
        public int Total => Current + Bonus;
        public int RestsRemaining = MaximumRests;
        public int Fatigue => Math.Min(MaximumFatigue, drinkFatigue + (actionsSinceSleep >= ActionsBeforeSleep
            ? FatigueFromRoutine : actionsSinceRest * FatigueFromRoutine / ActionsBeforeRest));
        public int Limit => Full - Fatigue;
        public int AvailableDrinkEnergy => Bonus == 0 ? Math.Min(DrinkEnergy, Full - Current) : 0;

        internal bool IsValid => Current >= 0 && Bonus >= 0 && Bonus <= DrinkEnergy && Total <= Full
            && RestsRemaining >= 0 && RestsRemaining <= MaximumRests && actionsSinceRest >= 0
            && actionsSinceRest <= ActionsBeforeRest && actionsSinceSleep >= 0 && actionsSinceSleep <= ActionsBeforeSleep
            && drinkFatigue >= 0 && drinkFatigue <= MaximumFatigue && decayTime >= 0 && decayTime < 1;

        public void Spend(int amount)
        {
            if (amount <= 0) return;
            int usedBonus = Math.Min(Bonus, amount);
            Current -= amount - usedBonus;
            ConsumeBonus(usedBonus);
            actionsSinceRest = Math.Min(ActionsBeforeRest, actionsSinceRest + 1);
            actionsSinceSleep = Math.Min(ActionsBeforeSleep, actionsSinceSleep + 1);
        }

        public int AvailableRecovery(int amount) => Math.Min(amount, Math.Max(0, Math.Min(Limit, Full - Bonus) - Current));

        public void Recover(int amount) => Current += AvailableRecovery(amount);

        public void Rest(int amount)
        {
            RestsRemaining--;
            actionsSinceRest = 0;
            Recover(amount);
        }

        public void Sleep()
        {
            actionsSinceRest = 0;
            actionsSinceSleep = 0;
            drinkFatigue = 0;
            Bonus = 0;
            Current = Full;
            RestsRemaining = MaximumRests;
        }

        public void SkipSleep()
        {
            actionsSinceSleep = ActionsBeforeSleep;
            ConsumeBonus(Bonus);
            RestsRemaining = MaximumRests;
        }

        public void Drink()
        {
            Bonus = AvailableDrinkEnergy;
            decayTime = 0;
        }

        public bool Tick(float seconds)
        {
            if (Bonus == 0 || seconds <= 0) return false;
            decayTime += seconds;
            int lost = Math.Min(Bonus, (int)decayTime);
            decayTime -= lost;
            ConsumeBonus(lost);
            return lost > 0;
        }

        private void ConsumeBonus(int amount)
        {
            if (amount == 0) return;
            Bonus -= amount;
            if (Bonus != 0) return;

            Current = Math.Max(0, Current - DrinkCrashEnergy);
            drinkFatigue = Math.Min(MaximumFatigue, drinkFatigue + DrinkCrashFatigue);
        }
    }
}

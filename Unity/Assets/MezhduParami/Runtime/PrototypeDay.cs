using UnityEngine;

namespace MezhduParami
{
    // The slice uses three representative days. Its length is explicit so it
    // cannot silently become the complete twelve-day first-year calendar.
    public sealed class PrototypeDay
    {
        public const int PeriodsPerDay = 3;
        public SandboxState Progress { get; }
        public int TotalDays { get; }
        public int DayNumber => Progress.DayNumber;
        public int Period { get; private set; }
        public int Money => Progress.Money;
        public int Energy => Progress.Energy;
        public int RecoveryLimit => Progress.RecoveryLimit;
        public int Fatigue => Progress.Fatigue;
        public int RestsRemaining => Progress.RestsRemaining;
        public int IntelligenceExperience => Progress.IntelligenceExperience;
        public int Readiness => Progress.Readiness;
        public bool HasWorked { get; private set; }
        public const int SnackPrice = 20;
        public int SnacksBought => Progress.SnacksBought;
        public int SnackRecovery => Progress.SnackRecovery;
        public bool BookRead => Progress.BookRead;
        public bool IsComplete => Period >= PeriodsPerDay;
        public bool IsFinished => IsComplete && DayNumber == TotalDays;
        public int IntelligenceLevel => Progress.IntelligenceLevel;
        public string PeriodLabel => IsComplete ? "День завершён"
            : new[] { "Утро", "День", "Вечер" }[Period];

        public PrototypeDay(int totalDays = 3)
        {
            if (totalDays < 1) throw new System.ArgumentOutOfRangeException(nameof(totalDays));
            TotalDays = totalDays;
            Progress = new SandboxState();
        }

        internal PrototypeDay(StorySave data)
        {
            TotalDays = 3;
            Progress = SandboxState.Restore(data.progress);
            Period = data.period;
            HasWorked = data.worked;
        }

        internal void FinishReading()
        {
            if (IsComplete) throw new System.InvalidOperationException();
            Period++;
        }

        public bool CanPerform(ActivityDefinition activity, out string reason)
        {
            if (activity == null || string.IsNullOrWhiteSpace(activity.Id))
                reason = "Занятие не настроено.";
            else if (IsComplete)
                reason = "Все три периода использованы.";
            else if (activity.Id == "study") return Progress.CanStudy(-activity.EnergyDelta, out reason);
            else if (activity.Id == "story.train") return Progress.CanTrain(out reason);
            else if (activity.Id == "story.rehearse") return Progress.CanRehearse(out reason);
            else if (activity.Id == "rest" && RestsRemaining == 0)
                reason = "Оба отдыха на сегодня использованы. Можно лечь спать.";
            else if (activity.IsWork && HasWorked)
                reason = "Сегодня уже была оплачиваемая смена.";
            else if (Money + activity.MoneyDelta < 0)
                reason = "Недостаточно денег.";
            else if (Energy + activity.EnergyDelta < 0)
                reason = "Недостаточно энергии. Можно отдохнуть.";
            else
            {
                reason = string.Empty;
                return true;
            }
            return false;
        }

        public bool TryPerform(ActivityDefinition activity, out string reason)
        {
            if (!CanPerform(activity, out reason)) return false;
            if (!Progress.ApplyActivity(activity, out reason)) return false;
            if (activity.IsWork) HasWorked = true;
            Period++;
            return true;
        }

        public bool CanBuySnack(out string reason)
        {
            if (IsComplete) reason = "День завершён.";
            else if (SnacksBought >= 2) reason = "Оба перекуса уже куплены.";
            else if (Money < SnackPrice) reason = "Недостаточно денег.";
            else if (SnackRecovery == 0) reason = "Энергия уже на пределе восстановления.";
            else
            {
                reason = "";
                return true;
            }
            return false;
        }

        public bool TryBuySnack(out string message)
        {
            if (!CanBuySnack(out message)) return false;
            return Progress.BuySnack(out message) && Progress.EatSnack(out message);
        }

        public bool TrySleep(out string reason)
        {
            if (IsFinished)
            {
                reason = "Тестовый сценарий завершён.";
                return false;
            }
            bool lastDay = DayNumber == TotalDays;
            Progress.EndDay(false, !lastDay);
            if (lastDay) Period = PeriodsPerDay;
            else StartMorning();
            reason = string.Empty;
            return true;
        }

        public bool TrySkipSleep(out string reason)
        {
            if (!IsComplete || IsFinished)
            {
                reason = "Пропустить сон можно в конце дня.";
                return false;
            }
            Progress.EndDay(true, true);
            StartMorning();
            reason = string.Empty;
            return true;
        }

        private void StartMorning()
        {
            Period = 0;
            HasWorked = false;
        }
    }
}

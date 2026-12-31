using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Experience.ExperienceBar
{
    public class ExperienceBarPresenter
    {
        private readonly IExperienceBarView view;
        private readonly ISignalBus signalBus;
        private readonly IHasExperience entity;

        public ExperienceBarPresenter(IExperienceBarView view, ISignalBus signalBus, IHasExperience entity)
        {
            this.view = view;
            this.signalBus = signalBus;
            this.entity = entity;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<ExperienceResetSignal>(this.OnExperienceReset);
            this.signalBus.Subscribe<ExperienceGainedSignal>(this.OnExperienceGained);
            this.signalBus.Subscribe<LevelUpSignal>(this.OnLevelUp);
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<ExperienceResetSignal>(this.OnExperienceReset);
            this.signalBus.Unsubscribe<ExperienceGainedSignal>(this.OnExperienceGained);
            this.signalBus.Unsubscribe<LevelUpSignal>(this.OnLevelUp);
        }

        private void OnExperienceReset(ExperienceResetSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            this.view.SetLevel(signal.Target.Experience.Level);
            this.view.SetTo(0f);
        }

        private void OnExperienceGained(ExperienceGainedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            var percentage = signal.Target.Experience.GetPercentage();

            // Overflow means level-ups are about to publish; let AnimateLevelUp celebrate the fill.
            if (percentage >= 1f)
            {
                return;
            }

            this.view.AnimateTo(percentage);
        }

        private void OnLevelUp(LevelUpSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            this.view.SetLevel(signal.NewLevel);
            var percentage = signal.Target.Experience.GetPercentage();
            this.view.AnimateLevelUp(percentage);
        }
    }
}

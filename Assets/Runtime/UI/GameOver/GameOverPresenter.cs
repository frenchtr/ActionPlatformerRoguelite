using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.GameOver
{
    public class GameOverPresenter : IDisposable
    {
        private readonly IGameOverView view;
        private readonly ISignalBus signalBus;
        private readonly IHasHealth player;

        public GameOverPresenter(IGameOverView view, ISignalBus signalBus, IHasHealth player)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.player = player ?? throw new ArgumentNullException(nameof(player));
        }

        public void Initialize()
        {
            this.view.Hide();
            this.view.RestartClicked += this.OnRestartClicked;
            this.signalBus.Subscribe<KilledSignal>(this.OnKilled);
        }

        public void Dispose()
        {
            this.view.RestartClicked -= this.OnRestartClicked;
            this.signalBus.Unsubscribe<KilledSignal>(this.OnKilled);
        }

        private void OnKilled(KilledSignal signal)
        {
            if (!ReferenceEquals(signal.Target, this.player))
            {
                return;
            }

            Time.timeScale = 0f;
            this.view.Show();
        }

        private void OnRestartClicked()
        {
            Time.timeScale = 1f;
            var scene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(scene.name);
        }
    }
}

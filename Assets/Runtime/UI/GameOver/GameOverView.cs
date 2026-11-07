using System;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.GameOver
{
    public class GameOverView : MonoBehaviour, IGameOverView
    {
        [SerializeField]
        private GameObject root;
        [SerializeField]
        private Button restartButton;

        public event Action RestartClicked;

        private void Awake()
        {
            if (this.root == null)
            {
                this.root = this.gameObject;
            }

            this.Hide();
        }

        private void OnEnable()
        {
            if (this.restartButton != null)
            {
                this.restartButton.onClick.AddListener(this.OnRestartClicked);
            }
        }

        private void OnDisable()
        {
            if (this.restartButton != null)
            {
                this.restartButton.onClick.RemoveListener(this.OnRestartClicked);
            }
        }

        public void Show()
        {
            this.root.SetActive(true);
        }

        public void Hide()
        {
            this.root.SetActive(false);
        }

        private void OnRestartClicked()
        {
            this.RestartClicked?.Invoke();
        }
    }
}

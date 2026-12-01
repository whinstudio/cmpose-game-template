using System;
using Kturker.UnityBase.Core.Localization;
using Kturker.UnityBase.Core.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace Kturker.UnityBase.Features.Showcase.Common
{
    // The game-over panel of a showcase game scene (SceneBuilder builds it with the game shell's game-over card layout:
    // the score counting up, "New best!" with confetti); flag parts put their rows into ActionSlot. The card is actionsRow
    // shorter while nothing in ActionSlot shows (no ads flag, or no Continue now: FitActions, which the slot's parts call
    // when they change), like the game shell's card without Continue, so it keeps no empty band
    public sealed class GameOverView : MonoBehaviour, IGameOverView
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private CountUpText score;
        [SerializeField] private LocalizedText best;
        [SerializeField] private KitBadge newBest;
        [SerializeField] private Celebration celebration;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private RectTransform actionSlot;
        [SerializeField] private KitFitScale card;
        [SerializeField] private float actionsRow;

        public event Action RetryClicked;
        public event Action MenuClicked;

        public Transform ActionSlot => actionSlot;
        public bool IsShown => panel.activeSelf;

        private void Awake()
        {
            KitScreens.Hide(panel);
            retryButton.onClick.AddListener(OnRetry);
            menuButton.onClick.AddListener(OnMenu);
        }

        private void OnDestroy()
        {
            retryButton.onClick.RemoveListener(OnRetry);
            menuButton.onClick.RemoveListener(OnMenu);
        }

        public void Show(int scoreValue, int bestValue, bool isNewBest)
        {
            best.SetKey(ShowcaseKeys.Best, bestValue);
            newBest.gameObject.SetActive(isNewBest);
            KitScreens.Show(panel);
            FitActions();
            score.SetValue(0);
            score.CountTo(scoreValue);
            if (!isNewBest) return;
            newBest.Pop();
            celebration.Play();
        }

        public void Hide() => KitScreens.Hide(panel);

        // The card with or without the action slot's room: with it while any drawn part in the slot shows
        public void FitActions()
        {
            if (card == null || actionsRow <= 0f) return;
            var shown = false;
            foreach (var graphic in actionSlot.GetComponentsInChildren<Graphic>())
            {
                if (!graphic.enabled) continue;
                shown = true;
                break;
            }
            card.SetShortening(shown ? 0f : actionsRow);
        }

        private void OnRetry() => RetryClicked?.Invoke();

        private void OnMenu() => MenuClicked?.Invoke();
    }
}

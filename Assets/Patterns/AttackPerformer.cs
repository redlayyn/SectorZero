using System;
using UnityEngine;
using UnityEngine.UI;

namespace SectorZero.Patterns
{
    public class AttackPerformer : MonoBehaviour
    {
        [SerializeField] private PlayerCombatContext playerContext;
        [SerializeField] private Button[] strategyButtons;
        [SerializeField] private Color normalColor = new Color(0.25f, 0.28f, 0.35f, 1f);
        [SerializeField] private Color accentColor = new Color(1f, 0.55f, 0.1f, 1f);

        private IAttackStrategy[] strategies;
        private int currentIndex = -1;

        public event Action OnStrategySwitched;
        public event Action OnPlayerAttacked;

        public void Init(PlayerCombatContext context, Button[] buttons)
        {
            playerContext = context;
            strategyButtons = buttons;

            strategies = new IAttackStrategy[]
            {
                new SingleShotStrategy(),
                new SpreadShotStrategy(),
                new HeavyPulseStrategy()
            };

            for (int i = 0; i < strategyButtons.Length; i++)
            {
                int index = i;
                strategyButtons[i].onClick.RemoveAllListeners();
                strategyButtons[i].onClick.AddListener(() => SelectStrategy(index, true));
            }

            SelectStrategy(0, false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Q))
            {
                if (playerContext != null)
                {
                    playerContext.PerformAttack();
                    OnPlayerAttacked?.Invoke();
                }
            }
        }

        public void SelectStrategy(int index, bool notifySwitch)
        {
            if (strategies == null || index < 0 || index >= strategies.Length) return;

            currentIndex = index;
            if (playerContext != null)
            {
                playerContext.SetStrategy(strategies[index]);
            }

            UpdateButtonVisuals();

            if (notifySwitch)
            {
                OnStrategySwitched?.Invoke();
            }
        }

        private void UpdateButtonVisuals()
        {
            if (strategyButtons == null) return;

            for (int i = 0; i < strategyButtons.Length; i++)
            {
                if (strategyButtons[i] == null) continue;
                Image img = strategyButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    img.color = (i == currentIndex) ? accentColor : normalColor;
                }
            }
        }
    }
}

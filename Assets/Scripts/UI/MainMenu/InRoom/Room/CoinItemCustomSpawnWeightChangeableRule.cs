using NSMB.UI.Translation;
using Photon.Deterministic;
using Quantum;
using System.Globalization;
using UnityEngine;

namespace NSMB.UI.MainMenu.Submenus.InRoom {
    public class CoinItemCustomSpawnWeightChangeableRule : ChangeableRule {

        //---Properties
        public override bool CanIncreaseValue {
            get {
                if (!hasCustomWeight) {
                    return true;
                }
                if (customWeight <= CommandChangeCoinItemAdjustment.DisabledWeight) {
                    return true;
                }
                return customWeight + Step <= MaxWeight;
            }
        }
        public override bool CanDecreaseValue {
            get {
                if (!hasCustomWeight) {
                    return true;
                }
                return customWeight > CommandChangeCoinItemAdjustment.DisabledWeight;
            }
        }

        //---Serialized Variables
        [SerializeField] private AssetRef<CoinItemAsset> coinItem;
        [SerializeField] private float step = 0.25f;
        [SerializeField] private float maxValue = 5f;

        //---Private Variables
        private bool hasCustomWeight;
        private FP customWeight;

        private FP Step => FP.FromFloat_UNSAFE(step);
        private FP MaxWeight => FP.FromFloat_UNSAFE(maxValue);

        public override unsafe void Initialize() {
            base.Initialize();
            QuantumEvent.Subscribe<EventCoinItemCustomSpawnWeightChanged>(this, OnCustomWeightChanged);

            QuantumGame game = QuantumRunner.DefaultGame;
            if (game != null) {
                Frame f = game.Frames.Predicted;
                FindValue(f, ref f.Global->Rules);
            }
        }

        protected override unsafe void FindValue(Frame f, ref GameRules rules) {
            hasCustomWeight = false;
            customWeight = default;

            if (f.TryResolveDictionary(rules.CoinItemCustomSpawnWeights, out var weights)
                && weights.TryGetValue(coinItem, out FP weight)) {
                hasCustomWeight = true;
                customWeight = weight;
            }

            UpdateState();
        }

        private unsafe void OnCustomWeightChanged(EventCoinItemCustomSpawnWeightChanged e) {
            if (e.CoinItem != coinItem) {
                return;
            }

            Frame f = e.Game.Frames.Predicted;
            FindValue(f, ref f.Global->Rules);
        }

        protected override void IncreaseValueInternal() {
            if (!hasCustomWeight) {
                hasCustomWeight = true;
                customWeight = Step;
                cursorSfx.Play();
                SendCommand(customWeight);
                return;
            }

            if (customWeight <= CommandChangeCoinItemAdjustment.DisabledWeight) {
                hasCustomWeight = false;
                customWeight = default;
                cursorSfx.Play();
                SendCommand(CommandChangeCoinItemAdjustment.ResetWeight);
                return;
            }

            if (customWeight + Step <= MaxWeight) {
                customWeight += Step;
                cursorSfx.Play();
                SendCommand(customWeight);
            }
        }

        protected override void DecreaseValueInternal() {
            if (!hasCustomWeight) {
                hasCustomWeight = true;
                customWeight = CommandChangeCoinItemAdjustment.DisabledWeight;
                cursorSfx.Play();
                SendCommand(CommandChangeCoinItemAdjustment.DisabledWeight);
                return;
            }

            if (customWeight <= CommandChangeCoinItemAdjustment.DisabledWeight) {
                return;
            }

            if (customWeight <= Step) {
                hasCustomWeight = false;
                customWeight = default;
                cursorSfx.Play();
                SendCommand(CommandChangeCoinItemAdjustment.ResetWeight);
            } else {
                customWeight -= Step;
                cursorSfx.Play();
                SendCommand(customWeight);
            }
        }

        private unsafe void SendCommand(FP weight) {
            CommandChangeCoinItemAdjustment cmd = new() {
                CoinItem = coinItem,
                CustomWeight = weight,
            };

            QuantumGame game = QuantumRunner.DefaultGame;
            PlayerRef host = game.Frames.Predicted.Global->Host;
            if (game.PlayerIsLocal(host)) {
                game.SendCommand(game.GetLocalPlayerSlots()[game.GetLocalPlayers().IndexOf(host)], cmd);
            }
        }

        protected override void UpdateLabel() {
            TranslationManager tm = GlobalController.Instance.translationManager;
            string valueText;
            if (!hasCustomWeight) {
                valueText = tm.GetTranslation("ui.generic.default");
            } else if (customWeight <= CommandChangeCoinItemAdjustment.DisabledWeight) {
                valueText = tm.GetTranslation("ui.inroom.settings.game.coinitemweights.disabled");
            } else {
                string number = customWeight.AsFloat.ToString("0.###", CultureInfo.InvariantCulture);
                valueText = customWeight > FP._0 ? "+" + number : number;
            }
            label.text = labelPrefix + valueText + labelSuffix;
        }
    }
}

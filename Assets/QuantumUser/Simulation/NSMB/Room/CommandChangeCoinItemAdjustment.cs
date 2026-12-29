using Photon.Deterministic;

namespace Quantum {
    public unsafe class CommandChangeCoinItemAdjustment : DeterministicCommand, ILobbyCommand {

        // A custom weight <= FP.UseableMin disables the item. ResetWeight is a distinct sentinel
        // used to remove a custom weight and restore the default weight behavior without changing
        // the command protocol.
        public static FP DisabledWeight => FP.UseableMin;
        public static FP ResetWeight => FP.UseableMin - FP._1;

        public AssetRef<CoinItemAsset> CoinItem;
        public FP CustomWeight;

        public override void Serialize(BitStream stream) {
            stream.Serialize(ref CoinItem);
            stream.Serialize(ref CustomWeight);
        }

        public unsafe void Execute(Frame f, PlayerRef sender, PlayerData* playerData) {
            if (f.Global->GameState != GameState.PreGameRoom
                || !playerData->IsRoomHost(f)) {
                // Nuh uh uh... nice try big boy
                return;
            }

            if (CustomWeight == ResetWeight) {
                if (f.TryResolveDictionary(f.Global->Rules.CoinItemCustomSpawnWeights, out var existingWeights)
                    && existingWeights.TryGetValue(CoinItem, out _)) {
                    existingWeights.Remove(CoinItem);
                    f.Events.CoinItemCustomSpawnWeightChanged(CoinItem, default);
                }
                return;
            }

            if (CustomWeight == ResetWeight) {
                if (f.TryResolveDictionary(f.Global->Rules.CoinItemCustomSpawnWeights, out var existingWeights)
                    && existingWeights.TryGetValue(CoinItem, out _)) {
                    existingWeights.Remove(CoinItem);
                    f.Events.CoinItemCustomSpawnWeightChanged(CoinItem, default);
                }
                return;
            }

            if (!f.TryResolveDictionary(f.Global->Rules.CoinItemCustomSpawnWeights, out var customWeights)) {
                f.Global->Rules.CoinItemCustomSpawnWeights = customWeights = f.AllocateDictionary<AssetRef<CoinItemAsset>, FP>();
            }

            customWeights[CoinItem] = CustomWeight;
            f.Events.CoinItemCustomSpawnWeightChanged(CoinItem, CustomWeight);
        }
    }
}

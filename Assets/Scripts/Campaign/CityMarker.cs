using UnityEngine;

namespace Fetih.Campaign
{
    /// <summary>
    /// Haritadaki 3D şehir işaretçisi.
    /// İleride kendi 3D modelini (.fbx/.glb) bu objenin altındaki "ModelSlot" içine koyabilirsin.
    /// </summary>
    public class CityMarker : MonoBehaviour
    {
        public string cityId;
        public string displayName;
        public string factionId;
        public CityTier tier;
        public int garrison;
        public int taxPerMonth;
        public bool isPort;
        // Not: İsim tabelaları artık tüm şehir, köy ve hisarlarda SettlementNameplate (3D WorldSpace) ile çizilir.
    }
}

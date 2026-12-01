using System;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>Scene-local references to the authored geometry and its combat layout.</summary>
    [DisallowMultipleComponent]
    public sealed class FormationMapScene : MonoBehaviour
    {
        public FormationBattleTerrainAuthoring terrain;
        public GameObject[] canyonScenery = Array.Empty<GameObject>();
        public Transform gates;
    }
}

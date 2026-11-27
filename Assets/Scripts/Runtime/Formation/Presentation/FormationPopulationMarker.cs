using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        TextMesh populationMarker, populationMarkerShadow;
        int displayedPopulation = -1, displayedPopulationCap = -1;

        void LateUpdate()
        {
            if (!CanEditFormationView || FormationBattleOpeningActive)
            {
                if (populationMarker != null && populationMarker.gameObject.activeSelf)
                    populationMarker.gameObject.SetActive(false);
                return;
            }

            if (populationMarker == null) CreatePopulationMarker();
            var anchor = new Vector2((FormationBattleModel.DeploymentColumns - 1) * .5f, .65f);
            populationMarker.transform.position = ActorWorldPoint(anchor) + Vector3.up * .034f;
            if (!populationMarker.gameObject.activeSelf) populationMarker.gameObject.SetActive(true);

            int population = Model.EnabledCount;
            int cap = Shop.PopulationCap;
            if (displayedPopulation == population && displayedPopulationCap == cap) return;
            displayedPopulation = population;
            displayedPopulationCap = cap;
            populationMarker.text = populationMarkerShadow.text = $"{population} / {cap}";
            populationMarker.color = population >= cap ? FormationPreparationPalette.Amber : FormationPreparationPalette.Text;
        }

        void CreatePopulationMarker()
        {
            populationMarker = CreatePopulationText("Formation population marker", transform, 1);
            populationMarker.transform.rotation = Quaternion.Euler(90, 0, 0);
            populationMarkerShadow = CreatePopulationText("Population stencil shadow", populationMarker.transform, 0);
            populationMarkerShadow.transform.localPosition = new Vector3(.018f, -.024f, .006f);
            populationMarkerShadow.color = FormationPreparationPalette.Ink;
        }

        static TextMesh CreatePopulationText(string name, Transform parent, int sortingOrder)
        {
            var text = new GameObject(name).AddComponent<TextMesh>();
            text.transform.SetParent(parent, false);
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.font = ApprovedUi.Font(text.font, 700);
            text.fontSize = 96;
            text.characterSize = .1f;
            var renderer = text.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = text.font.material;
            // Preparation actors sort later so their bodies can cover floor markings.
            renderer.sortingOrder = sortingOrder;
            return text;
        }
    }
}

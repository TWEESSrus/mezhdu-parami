using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MezhduParami
{
    public sealed class SandboxShopView : MonoBehaviour
    {
        public TMP_Text Balance;
        public TMP_Text[] Descriptions;

        public void Refresh(SandboxState state, Button[] choices)
        {
            Balance.text = $"Деньги {state.Money}";
            bool[] owned = { state.BookOwned, state.SnacksBought >= 2, state.HasEnergyDrink,
                state.TrainingCourseOwned, state.CommunicationGuideOwned };
            int[] prices = { 60, 20, SandboxState.EnergyDrinkPrice, SandboxState.TrainingCoursePrice,
                SandboxState.CommunicationGuidePrice };
            Descriptions[1].text = $"До 20 энергии · осталось {2 - state.SnacksBought}";
            for (int i = 0; i < choices.Length; i++)
            {
                choices[i].gameObject.SetActive(true);
                choices[i].interactable = !owned[i] && state.Money >= prices[i];
                choices[i].GetComponentInChildren<TMP_Text>(true).text = owned[i]
                    ? (i == 1 ? "Продано" : "Куплено") : "Купить";
            }
        }
    }
}

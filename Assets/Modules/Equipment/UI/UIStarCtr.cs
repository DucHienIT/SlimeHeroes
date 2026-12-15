using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Imba.Equipment.UI
{
    /// <summary>Row of stars (up to 5); above 5 shows a single "evolved" star instead.</summary>
    public class UIStarCtr : MonoBehaviour
    {
        [SerializeField] private Image[] starImages;
        [SerializeField] private Image evoStarImage;
        [SerializeField] private GameObject groupStar;

        private Coroutine _blinkCoroutine;
        private int _blinkingIndex = -1;

        public void DisplayStars(int countStar, bool isShowUpgrade = false)
        {
            StopBlinking();
            if (countStar <= 5)
            {
                groupStar.SetActive(true);
                for (int i = 0; i < starImages.Length; i++)
                    starImages[i].gameObject.SetActive(i < countStar);
                if (evoStarImage != null) evoStarImage.gameObject.SetActive(false);
                if (isShowUpgrade) StartBlinking(countStar + 1); // same index as the original game code
            }
            else
            {
                if (evoStarImage != null) evoStarImage.gameObject.SetActive(true);
                groupStar.SetActive(false);
            }
        }

        private void OnDisable() => StopBlinking();

        private void StartBlinking(int index)
        {
            if (index >= starImages.Length || !isActiveAndEnabled) return;
            _blinkingIndex = index;
            _blinkCoroutine = StartCoroutine(BlinkStar(index));
        }

        private void StopBlinking()
        {
            if (_blinkCoroutine != null)
            {
                StopCoroutine(_blinkCoroutine);
                _blinkCoroutine = null;
            }
            if (_blinkingIndex != -1)
            {
                starImages[_blinkingIndex].gameObject.SetActive(false);
                _blinkingIndex = -1;
            }
        }

        private IEnumerator BlinkStar(int index)
        {
            var wait = new WaitForSeconds(0.5f);
            while (true)
            {
                starImages[index].gameObject.SetActive(true);
                yield return wait;
                starImages[index].gameObject.SetActive(false);
                yield return wait;
            }
        }
    }
}

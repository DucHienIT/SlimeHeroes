using TMPro;
using UnityEngine;

namespace Imba.Equipment.UI
{
    public class LockNotiUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _textNoti = null;

        public void Show(string noti)
        {
            _textNoti.text = noti;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}

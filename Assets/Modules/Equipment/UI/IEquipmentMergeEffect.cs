using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imba.Equipment.UI
{
    /// <summary>Optional merge animation, supplied by the host game (<see cref="EquipmentUIEvents.MergeEffect"/>), so
    /// the module needs no tween library. Without one the merge happens on the tap, as shipped.</summary>
    public interface IEquipmentMergeEffect
    {
        /// <summary>The Merge button was pressed: animate the input cards into the result slot, then call
        /// <paramref name="merge"/> once (the items are merged and the result popup opens then). Moved cards must be
        /// put back first. If the effect is cut short (the screen closed), <paramref name="merge"/> is never called
        /// and nothing is merged.</summary>
        void PlayGather(IReadOnlyList<RectTransform> inputs, RectTransform result, Action merge);

        /// <summary>The merge-complete popup just opened on <paramref name="card"/> (the new item's card).</summary>
        void PlayReveal(RectTransform card);
    }
}

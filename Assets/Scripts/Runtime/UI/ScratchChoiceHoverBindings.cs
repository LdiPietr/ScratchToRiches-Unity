using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class ScratchChoiceHoverBindings
{
    private readonly List<(EventTrigger trigger, EventTrigger.Entry entry)> bindings = new();

    public void Add(Selectable button, Func<bool> enabled)
    {
        if (button == null) return;
        var trigger = button.GetComponent<EventTrigger>() ?? button.gameObject.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(data =>
        {
            if (data is PointerEventData pointer && !pointer.dragging &&
                button.isActiveAndEnabled && button.IsInteractable() && enabled())
                ScratchIntroAudio.GetOrCreate().ChoiceHover();
        });
        trigger.triggers.Add(entry);
        bindings.Add((trigger, entry));
    }

    public void Clear()
    {
        foreach (var binding in bindings)
            if (binding.trigger != null) binding.trigger.triggers.Remove(binding.entry);
        bindings.Clear();
    }
}

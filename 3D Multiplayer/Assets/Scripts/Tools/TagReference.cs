using System;
using UnityEngine;

[Serializable]
public class TagReference
{
    [SerializeField] string tagName = "Untagged";

    // Not serialized, built from the name the first time it's used
    TagHandle handle;
    bool hasHandle;

    public TagHandle Handle
    {
        get
        {
            if (!hasHandle)
            {
                handle = TagHandle.GetExistingTag(tagName);
                hasHandle = true;
            }
            return handle;
        }
    }

    public string Name => tagName;

    public bool Matches(GameObject obj) => obj.CompareTag(Handle);
    public bool Matches(Component component) => component.CompareTag(Handle);
}
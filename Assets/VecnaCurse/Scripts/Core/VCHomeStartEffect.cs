using System.Collections;
using UnityEngine;

/// <summary>
/// What happens on the Home menu's Start before the game loads. Each Home environment has its own
/// (the lab gate surges, the basement lights die). It must end with the screen covered by the fader.
/// </summary>
public abstract class VCHomeStartEffect : MonoBehaviour
{
    public abstract IEnumerator Play();
}

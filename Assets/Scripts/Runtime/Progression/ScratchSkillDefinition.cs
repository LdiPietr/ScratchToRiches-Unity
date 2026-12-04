using UnityEngine;

[CreateAssetMenu(fileName = "Skill", menuName = "Scratchaholic/Skill Definition")]
public sealed class ScratchSkillDefinition : ScriptableObject
{
    [Tooltip("Disable to remove this skill from the active catalog without deleting saved progress.")]
    public bool included = true;
    public ScratchSkillCatalogV2.Entry data = new ScratchSkillCatalogV2.Entry();
}

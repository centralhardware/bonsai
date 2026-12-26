namespace Bonsai.Areas.Admin.Logic.Tree;

/// <summary>
/// What the current tree layouts were built from.
/// Kept in memory only, so the first change after a restart (e.g. an upgrade) always rebuilds the trees.
/// </summary>
public class TreeLayoutState
{
    /// <summary>
    /// Input hash of the last successful layout job, or null if unknown.
    /// </summary>
    public string LastInputHash { get; set; }
}

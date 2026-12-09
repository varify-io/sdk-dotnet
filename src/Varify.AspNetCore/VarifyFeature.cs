namespace Varify.AspNetCore;

internal sealed class VarifyFeature(VarifyVisitor visitor, bool evaluated)
{
    public VarifyVisitor Visitor { get; } = visitor;

    /// <summary>Whether <c>UseVarify()</c> evaluated the visitor, rather than a read before it ran.</summary>
    public bool Evaluated { get; } = evaluated;
}

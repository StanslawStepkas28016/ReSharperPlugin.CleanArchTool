using System.Linq;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Tree;

namespace ReSharperPlugin.CleanArchTool;

/// <summary>
///     Finds properties of classes from the solution that are assigned from outside of their class
///     although they could have a private setter.
/// </summary>
public static class PropertySetterFinder
{
    /// <summary>
    ///     The property assigned by <c>c.Name = "x"</c> when its setter is not private, or null.
    ///     Assignments inside the declaring class, init-only setters and members that cannot have
    ///     a private setter (abstract, virtual, override, interface members) are left alone.
    /// </summary>
    public static IProperty FindAssignedPropertyWithOpenSetter(
        IAssignmentExpression assignment
    )
    {
        if (assignment.Dest is not IReferenceExpression reference) return null;
        if (reference.Reference.Resolve().DeclaredElement is not IProperty property) return null;

        if (property.ContainingType is not IClass containingClass) return null;
        if (property.IsAbstract || property.IsVirtual || property.IsOverride) return null;
        if (property.ExplicitImplementations.Count > 0) return null;

        var setter = property.Setter;
        if (setter == null || setter.GetAccessRights() == AccessRights.PRIVATE) return null;

        var declaration = GetPropertyDeclaration(property);
        if (declaration?.AccessorDeclarations.All(accessor => accessor.Kind != AccessorKind.SETTER) != false)
            return null;

        var assigningType = assignment.GetContainingNode<ITypeDeclaration>()?.DeclaredElement;
        for (var type = assigningType; type != null; type = type.GetContainingType())
            if (type.Equals(containingClass))
                return null;

        return property;
    }

    public static IPropertyDeclaration GetPropertyDeclaration(
        IProperty property
    )
    {
        return property.GetDeclarations().OfType<IPropertyDeclaration>().FirstOrDefault();
    }
}

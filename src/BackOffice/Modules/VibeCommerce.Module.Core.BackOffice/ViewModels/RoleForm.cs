using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Core.BackOffice.ViewModels;

/// <summary>A staff role and the permissions it grants.</summary>
public class RoleForm
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(256)]
    public string Name { get; set; }

    [StringLength(450)]
    public string Description { get; set; }

    /// <summary>Permission names (see the catalog); unknown names are refused.</summary>
    public IList<string> Permissions { get; set; } = [];

    /// <summary>Read only: seeded role (cannot be renamed or deleted).</summary>
    public bool IsSystem { get; set; }

    /// <summary>Read only: the admin role, which holds every permission and cannot be edited.</summary>
    public bool IsAdmin { get; set; }

    /// <summary>Read only: the signed-in staff member may change this role (they hold every permission it grants).</summary>
    public bool CanEdit { get; set; }

    /// <summary>Read only: staff members holding the role.</summary>
    public int UserCount { get; set; }
}

/// <summary>A row of the staff role list.</summary>
public record RoleListItem(long Id, string Name, string Description, bool IsSystem, bool IsAdmin, int UserCount, int PermissionCount, bool CanEdit);

/// <summary>A permission of the role editor.</summary>
public record PermissionItem(string Name, string Label, string Description);

/// <summary>Permissions of one group of the role editor, in declaration order.</summary>
public record PermissionGroup(string Name, IReadOnlyList<PermissionItem> Permissions);

/// <summary>A staff role the staff form can offer: <see cref="CanAssign"/> false when it grants more than the signed-in user holds.</summary>
public record StaffRoleOption(long Id, string Name, string Description, bool IsAdmin, bool CanAssign);

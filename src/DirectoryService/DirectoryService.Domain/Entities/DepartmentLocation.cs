using System;
using DirectoryService.Domain.ValueObject;

namespace DirectoryService.Domain.Entities;

// Свзязь между подразделением и локацией
public class DepartmentLocation
{
    public DepartmentId DepartmentId {get; }
    public LocationId LocationId {get; }

    public Department Department {get;}
    public Location Location {get; }

    internal DepartmentLocation (Department department, Location location)
    {
        if (department is null)
        {
            throw new ArgumentNullException(nameof(department));
        }
        if (location is null)
        {
            throw new ArgumentNullException(nameof(location));
        }
        DepartmentId = department.Id;
        LocationId = location.Id;

        Department = department;
        Location = location;
    }
}
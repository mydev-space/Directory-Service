using System;
using DirectoryService.Domain.ValueObject;

namespace DirectoryService.Domain.Entities
{
    // Свзяь между подразделением и должностью
    public class DepartmentPosition
    {
        public DepartmentId DepartmentId { get; }
        public PositionId PositionId {get; }

        public Department Department {get;}
        public Position Position {get; }

        internal DepartmentPosition(Department department, Position position)
        {
            if (department is null)
            {
                throw new ArgumentNullException(nameof(department));
            }
            if (position is null)
            {
                throw new ArgumentNullException(nameof(position));
            }
            DepartmentId = department.Id;
            PositionId = position.Id;

            Department = department;
            Position = position;
        }
    }
}
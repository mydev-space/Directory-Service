using System;
using DirectoryService.Domain.ValueObject;

namespace DirectoryService.Domain.Entities
{
    // Свзяь между подразделением и должностью.
    // Ранг принадлежит именно связи: одна и та же должность
    // в разных подразделениях может иметь разную значимость
    public class DepartmentPosition
    {
        public DepartmentId DepartmentId { get; }
        public PositionId PositionId {get; }

        public Department Department {get;}
        public Position Position {get; }

        // Ранг должности в этом подразделении, уникален внутри подразделения
        public PositionRank Rank { get; private set; }

        internal DepartmentPosition(Department department, Position position, PositionRank rank)
        {
            if (department is null)
            {
                throw new ArgumentNullException(nameof(department));
            }
            if (position is null)
            {
                throw new ArgumentNullException(nameof(position));
            }
            if (rank is null)
            {
                throw new ArgumentNullException(nameof(rank));
            }
            DepartmentId = department.Id;
            PositionId = position.Id;

            Department = department;
            Position = position;
            Rank = rank;
        }

        // Меняет ранг. Доступно только подразделению,
        // которое само следит за уникальностью рангов
        internal void ChangeRank(PositionRank newRank)
        {
            if (newRank is null)
            {
                throw new ArgumentNullException(nameof(newRank));
            }

            Rank = newRank;
        }
    }
}
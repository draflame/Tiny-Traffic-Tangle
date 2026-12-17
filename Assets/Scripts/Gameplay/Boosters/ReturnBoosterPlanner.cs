using System.Linq;
using TTT.Data.Boosters;

namespace TTT.Gameplay.Boosters
{
    public static class ReturnBoosterPlanner
    {
        public static bool TryPlan(BoosterType type, GameSession source, CarTransitRecord[] records,
            out BoosterActionPlan plan, out string reason)
        {
            plan = null; reason = null;
            if (records.Length == 0) { reason = "Không có xe để hoàn tác."; return false; }
            var next = source.Clone();
            foreach (var record in records)
            {
                if (!next.Queue.TryGetCar(record.Car.Cell, out var car) || car.Color != record.Car.Color
                    || record.Path.Count == 0 || record.Path[0] != car.Cell || !next.Board.IsExit(record.Path[record.Path.Count - 1])
                    || record.Path.Any(cell => !next.Board.IsFloor(cell) || next.Board.IsOccupied(cell)))
                { reason = "Đường trả xe không còn hợp lệ."; return false; }
                for (var i = 1; i < record.Path.Count; i++)
                    if ((record.Path[i] - record.Path[i - 1]).sqrMagnitude != 1)
                    { reason = "Đường trả xe không liên tục."; return false; }
                if (!next.Board.TryRestoreCar(car)) { reason = "Ô gốc không còn trống."; return false; }
                next.Queue.RemoveCar(car.Cell); next.History.Remove(car.Cell);
            }
            if (type == BoosterType.SuperUndo) next.History.ClearUndo();
            plan = new BoosterActionPlan(type, source, next, records); return true;
        }
    }
}

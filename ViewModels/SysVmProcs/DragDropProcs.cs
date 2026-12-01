using Smec.Models;
using Smec.ViewModels;
using System.Windows.Input;
using DragDropEffects = System.Windows.DragDropEffects;
using Point = System.Windows.Point;

namespace Smec.ViewModels
{
    public partial class SysViewModel : ObservableObject
    {
        private NodeVm? _primaryDraggedNode;
        private readonly Dictionary<NodeVm, GridPoint> _draggedNodesInitialLocations = [];
        private GridPoint _lastGridPoint;
        public GridPoint LastGridPoint => _lastGridPoint;


        public void StartDrag(NodeVm primaryNode, IEnumerable<NodeVm>? selectedNodes = null)
        {
            _primaryDraggedNode = primaryNode;
            _draggedNodesInitialLocations.Clear();

            // Сохраняем смещение курсора относительно (0, 0) ведущего компонента
            _lastGridPoint = primaryNode.Model.Location;

            // Запоминаем стартовые координаты в узлах сетки (GridPoint) для всей группы
            var nodesToTrack = selectedNodes ?? [primaryNode];
            foreach (var node in nodesToTrack)
            {
                _draggedNodesInitialLocations[node] = node.Model.Location;
            }
        }

        // Переводит экранные пиксели (от мыши на Canvas) в ближайший целый узел сетки
        private GridPoint ScreenToGrid(Point pixelPoint, bool snapToHalfGrid = false)
        {
            double gridSize = CurrentGridSettings.GridSize;
            double step = snapToHalfGrid ? 0.5 : 1.0;

            double gx = Math.Round((pixelPoint.X / gridSize) / step) * step;
            double gy = Math.Round((pixelPoint.Y / gridSize) / step) * step;

            return new GridPoint(Math.Max(0, gx), Math.Max(0, gy));
        }



        /// <summary>
        /// Обновляет координаты при движении над холстом (работает и для Copy, и для Move).
        /// </summary>
        public void SetDropPoint(Point targetCenterPixel)
        {
            if (_primaryDraggedNode == null || !_draggedNodesInitialLocations.TryGetValue(_primaryDraggedNode, out GridPoint primaryStart))
                return;

            bool isHalfStep = Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);
            GridPoint currentGridPoint = ScreenToGrid(targetCenterPixel, isHalfStep);

            if (currentGridPoint == _lastGridPoint)
                return;

            _lastGridPoint = currentGridPoint;

            double deltaX = currentGridPoint.X - primaryStart.X;
            double deltaY = currentGridPoint.Y - primaryStart.Y;

            foreach (var (nodeVm, initialGridPos) in _draggedNodesInitialLocations)
            {
                double newX = Math.Round((initialGridPos.X + deltaX) * 2.0) / 2.0;
                double newY = Math.Round((initialGridPos.Y + deltaY) * 2.0) / 2.0;

                nodeVm.SetGridLocation(new GridPoint(newX, newY));
            }
        }



        /// <summary>
        /// Универсальное завершение или отмена перетаскивания.
        /// </summary>
        public void CompleteDragDrop(DragDropEffects result)
        {
            if (_primaryDraggedNode == null)
                return;

            switch (result)
            {
                case DragDropEffects.Move:
                    // Проверяем, действительно ли узел сдвинулся с исходной точки
                    if (_draggedNodesInitialLocations.TryGetValue(_primaryDraggedNode, out var startPos) &&
                        startPos != _primaryDraggedNode.Model.Location)
                    {
                        VmStatus = ModelStatus.VisualChanged;
                    }
                    break;

                case DragDropEffects.Copy:
                    // 1. Создаём копию модели в новой точке сетки
                    var newNode = _primaryDraggedNode.Model.CreateDefault();
                    newNode.Name = newNode.CategoryName;
                    newNode.Location = _lastGridPoint;

                    CurrentModel?.Nodes.Add(newNode);

                    // 3. Возвращаем исходный элемент (который тащили с зажатым Ctrl) на его старое место
                    // Пока не используется этот режим!
                    foreach (var (nodeVm, initialGridPos) in _draggedNodesInitialLocations)
                    {
                        nodeVm.SetGridLocation(initialGridPos);
                    }

                    VmStatus = ModelStatus.VisualChanged;
                    break;

                case DragDropEffects.None:
                    // Откатываем все задействованные узлы на их исходные позиции в сетке (через SetGridLocation!)
                    foreach (var (nodeVm, initialGridPos) in _draggedNodesInitialLocations)
                    {
                        nodeVm.SetGridLocation(initialGridPos);
                    }
                    break;
            }

            _draggedNodesInitialLocations.Clear();
            _primaryDraggedNode = null;
        }


    }
}

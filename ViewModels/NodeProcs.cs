using Smec.Models;
using Smec.ViewModels;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Application = System.Windows.Application;
using Button = System.Windows.Controls.Button;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Label = System.Windows.Controls.Label;
using Orientation = System.Windows.Controls.Orientation;
using Point = System.Windows.Point;
using TextBox = System.Windows.Controls.TextBox;

namespace Smec.ViewModels
{
    public partial class SysViewModel : ObservableObject
    {


        // Главное окно по этому событию в ListBoxNode выделяет переданные как параметр элементы
        public event Action<IEnumerable<NodeVm>>? RequestSelectNodes;


        public List<NodeVm> SelectedNodes { get; } = [];

        public void UpdateSelection(IEnumerable<NodeVm> selected)
        {
            SelectedNodes.Clear();
            SelectedNodes.AddRange(selected);

            CommandManager.InvalidateRequerySuggested();
        }

        private void RemoveNode(object? obj)
        {
            if (obj is not NodeVm clickedNode) return;

            // Если кликнутый узел есть в списке выделенных — удаляем всю выделенную группу
            if (SelectedNodes.Contains(clickedNode))
            {
                DeleteNodes(SelectedNodes);
            }
            else
            {
                // Иначе удаляем только тот узел, по которому кликнули правой кнопкой
                DeleteNodes([clickedNode]);
            }
        }

        /// <summary>
        /// Синхронно удаляет узлы и все привязанные к ним провода из Model
        /// </summary>
        public void DeleteNodes(IEnumerable<NodeVm> nodeVmsToDelete)
        {
            if (CurrentModel == null)
                return;

            // Просто удаляем Node из CurrentModel.Nodes —
            // SysModel сама удалит привязанные Links, а OnModelNodesChanged и OnModelLinksChanged сами очистят UI!
            foreach (var nodeVm in nodeVmsToDelete.ToList())
            {
                CurrentModel.Nodes.Remove(nodeVm.Model);
            }

            VmStatus = ModelStatus.LogicalChanged; // Удаление узлов — это логическое изменение модели, которое повлечёт за собой визуальные изменения
            UpdateContentBounds(); // Обновляем границ  ы холста после удаления узлов
        }


        private void CloneNode(object? obj)
        {
            if (obj is not NodeVm clickedNode) return;

            // Если узел входит в выделенную группу — клонируем всю группу, иначе только его
            if (SelectedNodes.Contains(clickedNode))
            {
                CloneNodes(SelectedNodes);
            }
            else
            {
                CloneNodes([clickedNode]);
            }
        }

        // <summary>
        /// Универсальный метод клонирования одного или группы узлов (Ctrl+D / контекстное меню).
        /// </summary>
        public void CloneNodes(IEnumerable<NodeVm> nodesToClone)
        {
            if (CurrentModel?.Nodes == null)
                return;

            var list = nodesToClone.ToList();
            if (list.Count == 0)
                return;

            var clonedModels = new List<Node>();

            foreach (var sourceVm in list)
            {
                // Используем Clone(), чтобы перенести все параметры (частоту генератора, номинал, поворот, зеркалирование)
                // При этом CopyPropertiesTo сам сбросит Designator, а Nodes.Add выдаст новый свободный номер!
                if (sourceVm.Model.Clone() is Node cloneNode)
                {
                    // Просто добавляем в модель — OnModelNodesChanged сам создаст NodeVm и добавит в Components!
                    CurrentModel.Nodes.Add(cloneNode);
                    clonedModels.Add(cloneNode);
                }
            }

            if (clonedModels.Count > 0)
            {
                // Находим автоматически созданные обёртки NodeVm в Components для передачи на выделение
                var newlyClonedVms = Components
                    .Where(vm => clonedModels.Contains(vm.Model))
                    .ToList();

                VmStatus = ModelStatus.LogicalChanged;
                UpdateContentBounds();
                RequestSelectNodes?.Invoke(newlyClonedVms);
            }
        }


        /// <summary>
        /// Сдвигает выделенные узлы на заданное количество клеток сетки (например, по стрелкам клавиатуры).
        /// </summary>
        public void MoveSelectedNodes(double deltaGridX, double deltaGridY)
        {
            if (SelectedNodes.Count == 0 || (Math.Abs(deltaGridX) < 1e-6 && Math.Abs(deltaGridY) < 1e-6))
                return;

            // Чтобы при упирании в левый/верхний край (0, 0) группа узлов не "сплющивалась" друг в друга,
            // ограничиваем общий сдвиг по самому крайнему узлу в выделении:
            double minX = SelectedNodes.Min(n => n.Model.Location.X);
            double minY = SelectedNodes.Min(n => n.Model.Location.Y);

            double actualDeltaX = Math.Max(-minX, deltaGridX);
            double actualDeltaY = Math.Max(-minY, deltaGridY);

            if (Math.Abs(actualDeltaX) < 1e-6 && Math.Abs(actualDeltaY) < 1e-6)
                return;

            foreach (var nodeVm in SelectedNodes)
            {
                var current = nodeVm.Model.Location;
                // Округляем до 0.5 клетки для защиты от накопления погрешности float/double
                double newX = Math.Round((current.X + actualDeltaX) * 2.0) / 2.0;
                double newY = Math.Round((current.Y + actualDeltaY) * 2.0) / 2.0;

                nodeVm.SetGridLocation(new GridPoint(newX, newY));
            }

            VmStatus = ModelStatus.VisualChanged;
            UpdateContentBounds();
        }


        private List<NodeVm> ResolveTargetNodes(object? obj)
        {
            if (obj is NodeVm clickedNode)
                return SelectedNodes.Contains(clickedNode) ? [.. SelectedNodes] : [clickedNode];

            return [.. SelectedNodes];
        }

        private bool CanTransformNode(object? obj)
        {
            if (IsSimulating || CurrentModel == null)
            {
                return false;
            }

            //TODO  добавить к горячим клавишам поворота и отражения Ctrl
            if (Keyboard.FocusedElement is TextBox)
            {
                return false;
            }

            return ResolveTargetNodes(obj).Count > 0;
        }



        private void RotateNode(object? obj, int deltaAngle)
        {
            var targets = ResolveTargetNodes(obj);
            if (targets.Count == 0) return;

            foreach (var node in targets)
            {
                int effectiveDelta = (node.MirrorX ^ node.MirrorY) ? -deltaAngle : deltaAngle;
                node.Rotation += effectiveDelta;
            }

            VmStatus = ModelStatus.VisualChanged;
            UpdateContentBounds();
        }


        private void MirrorNodeX(object? obj)
        {
            var targets = ResolveTargetNodes(obj);
            if (targets.Count == 0) return;

            foreach (var node in targets)
                node.MirrorX = !node.MirrorX;

            VmStatus = ModelStatus.VisualChanged;
            UpdateContentBounds();
        }

        private void MirrorNodeY(object? obj)
        {
            var targets = ResolveTargetNodes(obj);
            if (targets.Count == 0) return;

            foreach (var node in targets)
                node.MirrorY = !node.MirrorY;

            VmStatus = ModelStatus.VisualChanged;
            UpdateContentBounds();
        }



        private void ShowNodeProperties(object? obj)
        {
            if (obj is not NodeVm selectedNode) return;

            var window = new NodePropertiesWindow(selectedNode)
            {
                Owner = Application.Current.MainWindow
            };
            window.ShowDialog();

            VmStatus = ModelStatus.LogicalChanged;
            UpdateContentBounds();
        }
    }
}

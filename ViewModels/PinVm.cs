using Smec.Models;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Point = System.Windows.Point;

namespace Smec.ViewModels
{
    public class PinVm : ObservableObject, IDisposable
    {
        public NodePort? PortModel { get; }
        public PinDefinition Definition { get; private set; }


        // Локальные координаты пина(для СЛОЯ А)
        // (X1, Y1) — точка входа в корпус детали
        // (X2, Y2) — "горячий" конец пина (совпадает с StrokeEndLineCap="Round")
        public double X1 { get; private set; }
        public double Y1 { get; private set; }
        public double X2 { get; private set; }
        public double Y2 { get; private set; }

        // Неповорачиваемые экранные координаты подписей (для СЛОЯ Б)
        public double NameScreenX { get; private set; }
        public double NameScreenY { get; private set; }
        public double NumberScreenX { get; private set; }
        public double NumberScreenY { get; private set; }

        // Имя пина и его координаты внутри корпуса (например, "A", "B", "Y")
        public string Name => !string.IsNullOrWhiteSpace(PortModel?.Name) ? PortModel.Name : Definition.Name;
        public bool HasName => !string.IsNullOrWhiteSpace(Name) && Name != "~";
        public TextAlignment NameAlignment { get; private set; } = TextAlignment.Left;


        // Номер пина и его координаты снаружи корпуса (например, "1", "2")
        public string Number => PortModel?.PinNumber ?? Definition.Number;
        public bool HasNumber => !string.IsNullOrWhiteSpace(Number);

        public bool IsNameVisible => HasName && (PortModel?.Owner?.ShowPinNames ?? true);
        public bool IsNumberVisible => HasNumber && (PortModel?.Owner?.ShowPinNumbers ?? false);




        // 1. Исправленный State: берёт актуальное значение из PortModel (если привязан)
        private PortState _state = PortState.Undefined;
        public PortState State
        {
            get => PortModel?.State ?? _state;
            set => SetProperty(ref _state, value);
        }

        // 2. Исправленный HighlightStatus: по умолчанию null, чтобы не срабатывал триггер Value="Normal"
        private ObjectStatus? _highlightStatus = null;
        public ObjectStatus? HighlightStatus
        {
            get => _highlightStatus;
            set => SetProperty(ref _highlightStatus, value);
        }

        public PortDecorator Decorator => PortModel?.Decorator ?? PortDecorator.None;

        // Универсальная векторная фигура декоратора (Circle, Slash, BackSlash, Arrow)
        public Geometry? DecoratorGeometry { get; private set; }

       

       

        public PinVm(PinDefinition definition, double gridSize, NodePort? portModel = null)
        {
            Definition = definition;
            PortModel = portModel;

            if (PortModel is INotifyPropertyChanged notifyPort)
                notifyPort.PropertyChanged += OnPortModelPropertyChanged;

            if (PortModel?.Owner is INotifyPropertyChanged notifyOwner)
                notifyOwner.PropertyChanged += OnParentNodePropertyChanged;

            UpdateGeometry(gridSize);
        }


        private void OnParentNodePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Node.ShowPinNames))
                OnPropertyChanged(nameof(IsNameVisible));
            else if (e.PropertyName == nameof(Node.ShowPinNumbers))
                OnPropertyChanged(nameof(IsNumberVisible));
        }

        private void OnPortModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(NodePort.State))
                OnPropertyChanged(nameof(State));
            else if (e.PropertyName == nameof(NodePort.Name))
            {
                OnPropertyChanged(nameof(Name));
                OnPropertyChanged(nameof(HasName));
                OnPropertyChanged(nameof(IsNameVisible));
            }
        }

        public void UpdateDefinition(PinDefinition newDef, double gridSize)
        {
            Definition = newDef;
            UpdateGeometry(gridSize);
        }

        public void UpdateGeometry(double gridSize)
        {
            double rad = Definition.Orientation * Math.PI / 180.0;
            double cos = Math.Cos(rad);
            double sin = Math.Sin(rad);

            // (X2, Y2) — горячий конец пина (точка подключения провода)
            X2 = Definition.X * gridSize;
            Y2 = Definition.Y * gridSize;

            // (X1, Y1) — точка входа пина в корпус детали
            X1 = (Definition.X + cos * Definition.Length) * gridSize;
            Y1 = (Definition.Y + sin * Definition.Length) * gridSize;

            // Позиция имени пина считается от X1, Y1 (внутрь корпуса!)
            double margin = 0.25 * gridSize;
            NameScreenX = X1 + cos * margin;
            NameScreenY = Y1 + sin * margin - 6;

            // Позиция номера пина снаружи корпуса (чуть выше середины вывода)
            NumberScreenX = (X1 + X2) / 2.0 - 3;
            NumberScreenY = (Y1 + Y2) / 2.0 - 11;

            // Построение геометрии декоратора у границы корпуса (X1, Y1)
            DecoratorGeometry = BuildDecoratorGeometry(gridSize, cos, sin);

            OnPropertyChanged(nameof(X1));
            OnPropertyChanged(nameof(Y1));
            OnPropertyChanged(nameof(X2));
            OnPropertyChanged(nameof(Y2));
            OnPropertyChanged(nameof(NameScreenX));
            OnPropertyChanged(nameof(NameScreenY));
            OnPropertyChanged(nameof(DecoratorGeometry));
            OnPropertyChanged(nameof(NumberScreenX));
            OnPropertyChanged(nameof(NumberScreenY));


        }

        private Geometry? BuildDecoratorGeometry(double gridSize, double cos, double sin)
        {
            if (Decorator == PortDecorator.None)
                return null;

            // Нормаль (перпендикуляр к направлению пина)
            double nx = -sin;
            double ny = cos;
            double r = gridSize * 0.16; // Радиус кружка / полуразмер штриха

            // Центр декоратора сдвинут от стенки корпуса (X1, Y1) на радиус r вдоль линии пина
            double cx = X1/* - cos * r*/;
            double cy = Y1/* - sin * r*/;

            switch (Decorator)
            {
                case PortDecorator.Circle:
                    var ellipse = new EllipseGeometry(new Point(cx, cy), r, r);
                    ellipse.Freeze();
                    return ellipse;

                case PortDecorator.Slash:
                    {
                        var g = new LineGeometry(
                            new Point(cx - cos * r - nx * r, cy - sin * r - ny * r),
                            new Point(cx + cos * r + nx * r, cy + sin * r + ny * r));
                        g.Freeze();
                        return g;
                    }

                case PortDecorator.BackSlash:
                    {
                        var g = new LineGeometry(
                            new Point(cx - cos * r + nx * r, cy - sin * r + ny * r),
                            new Point(cx + cos * r - nx * r, cy + sin * r - ny * r));
                        g.Freeze();
                        return g;
                    }

                case PortDecorator.Arrow:
                    {
                        // Стрелка входа/выхода (например, для тактового входа CLK)
                        var fig = new PathFigure { StartPoint = new Point(X1 - nx * r, Y1 - ny * r), IsClosed = false };
                        fig.Segments.Add(new LineSegment(new Point(X1 + cos * (r * 1.4), Y1 + sin * (r * 1.4)), true));
                        fig.Segments.Add(new LineSegment(new Point(X1 + nx * r, Y1 + ny * r), true));
                        var pg = new PathGeometry([fig]);
                        pg.Freeze();
                        return pg;
                    }

                default:
                    return null;
            }
        }

        /// <summary>
        /// Пересчитывает экранные координаты подписей пина с учётом текущего поворота и отражения.
        /// </summary>
        public void UpdateLabelTransform(Transform graphicsTransform, double gridSize)
        {
            Point p1 = graphicsTransform.Transform(new Point(X1, Y1));
            Point p2 = graphicsTransform.Transform(new Point(X2, Y2));

            // Вектор направления внутрь корпуса (от кончика пина p2 к корпусу p1)
            Vector inward = p1 - p2;
            if (inward.Length > 0)
                inward.Normalize();
            else
                inward = new Vector(1, 0);

            bool isHorizontalPin = Math.Abs(inward.X) > 0.5;

            // 1. Имя пина (A, K, Б, Э, К снаружи вывода или X1, Y3, D, C, Q внутри корпуса)
            if (Definition.IsExternalName)
            {
                Point anchor = p1 - inward * 4.0;

                if (isHorizontalPin)
                {
                    NameAlignment = inward.X > 0 ? TextAlignment.Right : TextAlignment.Left;
                    NameScreenX = inward.X > 0 ? anchor.X - 24 : anchor.X;
                    NameScreenY = anchor.Y - 11; // Над горизонтальным выводом
                }
                else
                {
                    NameAlignment = TextAlignment.Left;
                    NameScreenX = anchor.X + 4;  // Справа от вертикального вывода
                    NameScreenY = anchor.Y - 6;
                }
            }
            else
            {
                double margin = 3.0;
                Point nameAnchor = p1 + inward * margin;

                if (inward.X > 0.5)
                {
                    NameAlignment = TextAlignment.Left;
                    NameScreenX = nameAnchor.X;
                }
                else if (inward.X < -0.5)
                {
                    NameAlignment = TextAlignment.Right;
                    NameScreenX = nameAnchor.X - 24;
                }
                else
                {
                    NameAlignment = TextAlignment.Center;
                    NameScreenX = nameAnchor.X - 12;
                }

                NameScreenY = nameAnchor.Y - 6;
            }

            // 2. Номер пина (снаружи корпуса: по центру вывода или ближе к кончику, если снаружи уже есть имя пина)
            Point numberAnchor = (Definition.IsExternalName && IsNameVisible)
                ? p2 + inward * 3.0
                : new Point((p1.X + p2.X) / 2.0, (p1.Y + p2.Y) / 2.0);

            NumberScreenX = isHorizontalPin ? numberAnchor.X - 3 : numberAnchor.X + 3;
            NumberScreenY = isHorizontalPin ? numberAnchor.Y - 11 : numberAnchor.Y - 6;

            OnPropertyChanged(nameof(NameScreenX));
            OnPropertyChanged(nameof(NameScreenY));
            OnPropertyChanged(nameof(NameAlignment));
            OnPropertyChanged(nameof(NumberScreenX));
            OnPropertyChanged(nameof(NumberScreenY));
        }


        // Отписка от событий модели порта и родительского узла при удалении
        public void Dispose()
        {
            if (PortModel is INotifyPropertyChanged notifyPort)
                notifyPort.PropertyChanged -= OnPortModelPropertyChanged;

            if (PortModel?.Owner is INotifyPropertyChanged notifyOwner)
                notifyOwner.PropertyChanged -= OnParentNodePropertyChanged;
        }
    }
}

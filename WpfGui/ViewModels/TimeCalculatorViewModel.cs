using AssimilationSoftware.TimeKeeper.Core.Annotations;
using AssimilationSoftware.TimeKeeper.Wpf.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    internal class TimeCalculatorViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        #region Fields
        private ICommand? _addCommand;
        private ICommand? _divideCommand;
        private ICommand? _multiplyCommand;
        private ICommand? _negateCommand;
        private ICommand? _nowCommand;
        private ICommand? _popCommand;
        private ICommand? _pushDateCommand;
        private ICommand? _pushTimeCommand;
        private ICommand? _pushScalarCommand;
        private ICommand? _subtractCommand;

        private int _dateYear;
        private int _dateMonth;
        private int _dateDay;
        private int _dateHour;
        private int _dateMinute;
        private int _dateSecond;
        private int _timeDays;
        private int _timeHours;
        private int _timeMinutes;
        private int _timeSeconds;
        private decimal _scalar;
        #endregion

        #region Methods
        [NotifyPropertyChangedInvocator]
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void AddExecuted()
        {
            if (DataStack[0] is DateTime)
            {
                var first = (DateTime)DataStack[0];
                var second = (TimeSpan)DataStack[1];
                DataStack[0] = (first + second);
                DataStack.RemoveAt(1);
            }
            else if (DataStack[0] is TimeSpan)
            {
                if (DataStack[1] is DateTime)
                {
                    var first = (TimeSpan)DataStack[0];
                    var second = (DateTime)DataStack[1];
                    DataStack[0] = (second + first);
                    DataStack.RemoveAt(1);
                }
                else if (DataStack[1] is TimeSpan)
                {
                    var first = (TimeSpan)DataStack[0];
                    var second = (TimeSpan)DataStack[1];
                    DataStack[0] = (first + second);
                    DataStack.RemoveAt(1);
                }
            }
            else if (DataStack[0] is Decimal first && DataStack[1] is Decimal second)
            {
                DataStack[0] = (second + first);
                DataStack.RemoveAt(1);
            }
            RaiseStackChanged();
        }

        public bool CanAdd()
        {
            return DataStack.Count > 1 && CanAdd(DataStack[0], DataStack[1]);
        }

        private bool CanAdd(object v1, object v2)
        {
            if (v1 is DateTime)
            {
                return v2 is TimeSpan;
            }
            else if (v1 is TimeSpan)
            {
                return v2 is DateTime || v2 is TimeSpan;
            }
            else if (v1 is decimal)
            {
                return v2 is decimal;
            }
            return false;
        }

        public void SubtractExecuted()
        {
            if (DataStack[0] is DateTime dt0)
            {
                if (DataStack[1] is DateTime dt1)
                {
                    DataStack[0] = dt1 - dt0;
                    DataStack.RemoveAt(1);
                }
                else if (DataStack[1] is TimeSpan ts1)
                {
                    DataStack[0] = dt0 - ts1;
                    DataStack.RemoveAt(1);
                }
            }
            else if (DataStack[0] is TimeSpan ts0)
            {
                if (DataStack[1] is DateTime dt1)
                {
                    DataStack[0] = (dt1 - ts0);
                    DataStack.RemoveAt(1);
                }
                else if (DataStack[1] is TimeSpan ts1)
                {
                    DataStack[0] = ts1 - ts0;
                    DataStack.RemoveAt(1);
                }
            }
            else if (DataStack[0] is Decimal first && DataStack[1] is Decimal second)
            {
                DataStack[0] = (second - first);
                DataStack.RemoveAt(1);
            }
            RaiseStackChanged();
        }

        public bool CanSubtract()
        {
            return DataStack.Count() > 1 && CanSubtract(DataStack[0], DataStack[1]);
        }

        public bool CanSubtract(object v1, object v2)
        {
            if (v1 is DateTime)
            {
                return v2 is DateTime || v2 is TimeSpan;
            }
            else if (v1 is TimeSpan)
            {
                return v2 is DateTime || v2 is TimeSpan;
            }
            else if (v1 is decimal)
            {
                return v2 is decimal;
            }
            return false;
        }

        public void MultiplyExecuted()
        {
            {
                if (DataStack[0] is TimeSpan a && DataStack[1] is decimal b)
                {
                    DataStack[0] = (new TimeSpan((long)(((TimeSpan)a).Ticks * (Decimal)b)));
                    DataStack.RemoveAt(1);
                }
                else if (DataStack[0] is decimal c && DataStack[1] is TimeSpan d)
                {
                    DataStack[0] = (new TimeSpan((long)(((TimeSpan)d).Ticks * (Decimal)c)));
                    DataStack.RemoveAt(1);
                }
                else if (DataStack[0] is decimal e && DataStack[1] is decimal f)
                {
                    DataStack[0] = ((Decimal)e * (Decimal)f);
                    DataStack.RemoveAt(1);
                }
            }
            RaiseStackChanged();
        }

        public void DivideExecuted()
        {
            if (DataStack[0] is TimeSpan g && DataStack[1] is TimeSpan h)
            {
                DataStack[0] = ((decimal)h.Ticks) / ((decimal)g.Ticks);
                DataStack.RemoveAt(1);
            }
            else if (DataStack[0] is TimeSpan a && DataStack[1] is decimal b)
            {
                DataStack[0] = (new TimeSpan((long)(((TimeSpan)a).Ticks / (Decimal)b)));
                DataStack.RemoveAt(1);
            }
            else if (DataStack[0] is decimal c && DataStack[1] is TimeSpan d)
            {
                DataStack[0] = (new TimeSpan((long)(((TimeSpan)d).Ticks / (Decimal)c)));
                DataStack.RemoveAt(1);
            }
            else if (DataStack[0] is decimal e && DataStack[1] is decimal f)
            {
                DataStack[0] = ((Decimal)f / (Decimal)e);
                DataStack.RemoveAt(1);
            }
            RaiseStackChanged();
        }

        public bool CanDivide()
        {
            return DataStack.Count() > 1 && CanDivide(DataStack[0], DataStack[1]);
        }

        public bool CanDivide(object v1, object v2)
        {
            if (v1 is TimeSpan)
            {
                return (v2 is TimeSpan v2ts && v2ts.Ticks != 0) || (v2 is decimal n0 && n0 != 0);
            }
            else if (v1 is decimal v1d)
            {
                return (v2 is TimeSpan && v1d != 0) || (v2 is decimal n0 && n0 != 0);
            }
            return false;
        }

        public bool CanMultiply()
        {
            return DataStack.Count > 1 && CanMultiply(DataStack[0], DataStack[1]);
        }

        private bool CanMultiply(object v1, object v2)
        {
            if (v1 is TimeSpan)
            {
                return v2 is decimal;
            }
            else if (v1 is decimal)
            {
                return v2 is decimal || v2 is TimeSpan;
            }
            return false;
        }

        private void NegateExecuted()
        {
            if (DataStack[0] is TimeSpan t)
            {
                DataStack[0] = -t;
            }
            else if (DataStack[0] is decimal d)
            {
                DataStack[0] = -d;
            }
            RaiseStackChanged();
        }

        public bool CanNegate()
        {
            return DataStack.Count() > 0 && (DataStack[0] is decimal || DataStack[0] is TimeSpan);
        }

        public void NowExecuted()
        {
            var now = DateTime.Now;
            DateYear = now.Year;
            DateMonth = now.Month;
            DateDay = now.Day;
            DateHour = now.Hour;
            DateMinute = now.Minute;
            DateSecond = now.Second;
        }

        public void PushDateExecuted()
        {
            DataStack.Insert(0, new DateTime(DateYear, DateMonth, DateDay, DateHour, DateMinute, DateSecond));
            DateYear = 0;
            DateMonth = 0;
            DateDay = 0;
            DateHour = 0;
            DateMinute = 0;
            DateSecond = 0;
            RaiseStackChanged();
        }

        public bool CanPushDate()
        {
            return DateTime.TryParse($"{DateYear}-{DateMonth}-{DateDay} {DateHour}:{DateMinute}:{DateSecond}", out _);
        }

        public void PushTimeExecuted()
        {
            DataStack.Insert(0, new TimeSpan(TimeDays, TimeHours, TimeMinutes, TimeSeconds));
            TimeDays = 0;
            TimeHours = 0;
            TimeMinutes = 0;
            TimeSeconds = 0;
            RaiseStackChanged();
        }

        public void PushScalarExecuted()
        {
            DataStack.Insert(0, Scalar);
            Scalar = 0;
            RaiseStackChanged();
        }

        public void PopExecuted()
        {
            if (DataStack[0] is DateTime d)
            {
                DateYear = d.Year;
                DateMonth = d.Month;
                DateDay = d.Day;
                DateHour = d.Hour;
                DateMinute = d.Minute;
                DateSecond = d.Second;
            }
            else if (DataStack[0] is TimeSpan t)
            {
                TimeDays = t.Days;
                TimeHours = t.Hours;
                TimeMinutes = t.Minutes;
                TimeSeconds = t.Seconds;
            }
            else
            {
                var s = (decimal)DataStack[0];
                Scalar = s;
            }
            DataStack.RemoveAt(0);
            RaiseStackChanged();
        }

        public bool CanPop()
        {
            return DataStack.Count > 0;
        }

        #endregion

        #region Properties
        public int DateYear
        {
            get => _dateYear;
            set
            {
                _dateYear = value;
                OnPropertyChanged();
            }
        }

        public int DateMonth
        {
            get => _dateMonth;
            set
            {
                _dateMonth = value;
                OnPropertyChanged();
            }
        }

        public int DateDay
        {
            get => _dateDay;
            set
            {
                _dateDay = value;
                OnPropertyChanged();
            }
        }

        public int DateHour
        {
            get => _dateHour;
            set
            {
                _dateHour = value;
                OnPropertyChanged();
            }
        }

        public int DateMinute
        {
            get => _dateMinute;
            set
            {
                _dateMinute = value;
                OnPropertyChanged();
            }
        }

        public int DateSecond
        {
            get => _dateSecond;
            set
            {
                _dateSecond = value;
                OnPropertyChanged();
            }
        }

        public int TimeDays
        {
            get => _timeDays;
            set
            {
                _timeDays = value;
                OnPropertyChanged();
            }
        }

        public int TimeHours
        {
            get => _timeHours;
            set
            {
                _timeHours = value;
                OnPropertyChanged();
            }
        }

        public int TimeMinutes
        {
            get => _timeMinutes;
            set
            {
                _timeMinutes = value;
                OnPropertyChanged();
            }
        }

        public int TimeSeconds
        {
            get => _timeSeconds;
            set
            {
                _timeSeconds = value;
                OnPropertyChanged();
            }
        }

        public decimal Scalar
        {
            get => _scalar;
            set
            {
                _scalar = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<object> DataStack { get; set; } = new ObservableCollection<object>();

        public string AnswerText { get => DataStack?.Count > 0 ? DataStack?[0]?.ToString() ?? string.Empty : string.Empty; set { } }

        public ICommand AddCommand => _addCommand ?? (_addCommand = new RelayCommand(AddExecuted, CanAdd));

        public ICommand DivideCommand => _divideCommand ?? (_divideCommand = new RelayCommand(DivideExecuted, CanDivide));

        public ICommand MultiplyCommand => _multiplyCommand ?? (_multiplyCommand = new RelayCommand(MultiplyExecuted, CanMultiply));

        public ICommand NegateCommand => _negateCommand ?? (_negateCommand = new RelayCommand(NegateExecuted, CanNegate));

        public ICommand NowCommand => _nowCommand ?? (_nowCommand = new RelayCommand(NowExecuted));

        public ICommand PopCommand => _popCommand ?? (_popCommand = new RelayCommand(PopExecuted, CanPop));

        public ICommand PushDateCommand => _pushDateCommand ?? (_pushDateCommand = new RelayCommand(PushDateExecuted, CanPushDate));

        public ICommand PushTimeCommand => _pushTimeCommand ?? (_pushTimeCommand = new RelayCommand(PushTimeExecuted));

        public ICommand PushScalarCommand => _pushScalarCommand ?? (_pushScalarCommand = new RelayCommand(PushScalarExecuted));

        public ICommand SubtractCommand => _subtractCommand ?? (_subtractCommand = new RelayCommand(SubtractExecuted, CanSubtract));

        internal void RaiseStackChanged()
        {
            OnPropertyChanged(nameof(AnswerText));
        }
        #endregion
    }
}

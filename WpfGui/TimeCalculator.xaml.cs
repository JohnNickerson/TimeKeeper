using System;
using System.Collections.Generic;
using System.Windows;

namespace AssimilationSoftware.TimeKeeper.Wpf
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class TimeCalculatorWindow : Window
    {
        private Stack<object> dtstack;

        public TimeCalculatorWindow()
        {
            InitializeComponent();

            dtstack = new Stack<object>();
        }

        private void PushDate_Click(object sender, RoutedEventArgs e)
        {
            if (YearBox.Text.Length == 0) YearBox.Text = "0";
            if (MonthBox.Text.Length == 0) MonthBox.Text = "1";
            if (DayBox.Text.Length == 0) DayBox.Text = "1";
            if (HourBox.Text.Length == 0) HourBox.Text = "0";
            if (MinuteBox.Text.Length == 0) MinuteBox.Text = "0";
            if (SecondBox.Text.Length == 0) SecondBox.Text = "0";
            dtstack.Push(new DateTime(Int32.Parse(YearBox.Text), Int32.Parse(MonthBox.Text), Int32.Parse(DayBox.Text),
                Int32.Parse(HourBox.Text), Int32.Parse(MinuteBox.Text), Int32.Parse(SecondBox.Text)));
            YearBox.Text = string.Empty;
            MonthBox.Text = string.Empty;
            DayBox.Text = string.Empty;
            HourBox.Text = string.Empty;
            MinuteBox.Text = string.Empty;
            SecondBox.Text = string.Empty;

            UpdateStackBox();
        }

        private void NowButton_Click(object sender, RoutedEventArgs e)
        {
            DateTime now = DateTime.Now;
            YearBox.Text = now.Year.ToString();
            MonthBox.Text = now.Month.ToString();
            DayBox.Text = now.Day.ToString();
            HourBox.Text = now.Hour.ToString();
            MinuteBox.Text = now.Minute.ToString();
            SecondBox.Text = now.Second.ToString();
        }

        private void PushTime_Click(object sender, RoutedEventArgs e)
        {
            if (TimeDayBox.Text.Length == 0) TimeDayBox.Text = "0";
            if (TimeHourBox.Text.Length == 0) TimeHourBox.Text = "0";
            if (TimeMinuteBox.Text.Length == 0) TimeMinuteBox.Text = "0";
            if (TimeSecondBox.Text.Length == 0) TimeSecondBox.Text = "0";
            dtstack.Push(new TimeSpan(Int32.Parse(TimeDayBox.Text),
                Int32.Parse(TimeHourBox.Text), Int32.Parse(TimeMinuteBox.Text), Int32.Parse(TimeSecondBox.Text)));
            TimeDayBox.Text = string.Empty;
            TimeHourBox.Text = string.Empty;
            TimeMinuteBox.Text = string.Empty;
            TimeSecondBox.Text = string.Empty;

            UpdateStackBox();
        }

        private void PushScalar_Click(object sender, RoutedEventArgs e)
        {
            if (ScalarBox.Text.Length == 0) ScalarBox.Text = "0";

            dtstack.Push(Decimal.Parse(ScalarBox.Text));

            ScalarBox.Text = string.Empty;

            UpdateStackBox();
        }


        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (dtstack.Count > 1)
            {
                if (dtstack.Peek() is DateTime)
                {
                    DateTime first = (DateTime)dtstack.Pop();
                    if (dtstack.Peek() is DateTime)
                    {
                        // Cannot do this. Ignore op.
                        dtstack.Push(first);
                    }
                    else
                    {
                        TimeSpan second = (TimeSpan)dtstack.Pop();
                        dtstack.Push(first + second);
                    }
                }
                else if (dtstack.Peek() is TimeSpan)
                {
                    TimeSpan first = (TimeSpan)dtstack.Pop();
                    if (dtstack.Peek() is DateTime)
                    {
                        DateTime second = (DateTime)dtstack.Pop();
                        dtstack.Push(second + first);
                    }
                    else
                    {
                        TimeSpan second = (TimeSpan)dtstack.Pop();
                        dtstack.Push(first + second);
                    }
                }
                else // Decimal
                {
                    Decimal first = (Decimal)dtstack.Pop();
                    if (dtstack.Peek() is Decimal)
                    {
                        Decimal second = (Decimal)dtstack.Pop();
                        dtstack.Push(second + first);
                    }
                    else
                    {
                        dtstack.Push(first);
                    }
                }
                UpdateStackBox();
            }
        }

        private void SubtractButton_Click(object sender, RoutedEventArgs e)
        {
            if (dtstack.Count > 1)
            {
                if (dtstack.Peek() is DateTime)
                {
                    DateTime first = (DateTime)dtstack.Pop();
                    if (dtstack.Peek() is DateTime)
                    {
                        DateTime second = (DateTime)dtstack.Pop();
                        dtstack.Push(first - second);
                    }
                    else
                    {
                        TimeSpan second = (TimeSpan)dtstack.Pop();
                        dtstack.Push(first - second);
                    }
                }
                else if (dtstack.Peek() is TimeSpan)
                {
                    TimeSpan first = (TimeSpan)dtstack.Pop();
                    if (dtstack.Peek() is DateTime)
                    {
                        DateTime second = (DateTime)dtstack.Pop();
                        dtstack.Push(second - first);
                    }
                    else
                    {
                        TimeSpan second = (TimeSpan)dtstack.Pop();
                        dtstack.Push(first - second);
                    }
                }
                else // Decimal
                {
                    Decimal a = (Decimal)dtstack.Pop();
                    if (dtstack.Peek() is decimal)
                    {
                        Decimal b = (Decimal)dtstack.Pop();
                        dtstack.Push(b - a);
                    }
                    else
                    {
                        dtstack.Push(a);
                    }
                }
                UpdateStackBox();
            }
        }

        private void PopButton_Click(object sender, RoutedEventArgs e)
        {
            if (dtstack.Count > 0)
            {
                if (dtstack.Peek() is DateTime)
                {
                    DateTime d = (DateTime)dtstack.Pop();
                    YearBox.Text = d.Year.ToString();
                    MonthBox.Text = d.Month.ToString();
                    DayBox.Text = d.Day.ToString();
                    HourBox.Text = d.Hour.ToString();
                    MinuteBox.Text = d.Minute.ToString();
                    SecondBox.Text = d.Second.ToString();
                }
                else if (dtstack.Peek() is TimeSpan)
                {
                    TimeSpan t = (TimeSpan)dtstack.Pop();
                    TimeDayBox.Text = t.Days.ToString();
                    TimeHourBox.Text = t.Hours.ToString();
                    TimeMinuteBox.Text = t.Minutes.ToString();
                    TimeSecondBox.Text = t.Seconds.ToString();
                }
                else
                {
                    Decimal s = (Decimal)dtstack.Pop();
                    ScalarBox.Text = s.ToString();
                }
                UpdateStackBox();
            }
        }

        private void MultiplyButton_Click(object sender, RoutedEventArgs e)
        {
            if (dtstack.Count > 1)
            {
                var a = dtstack.Pop();
                var b = dtstack.Pop();
                if (a is TimeSpan && b is decimal)
                {
                    dtstack.Push(new TimeSpan((long)(((TimeSpan)a).Ticks * (Decimal)b)));
                }
                else if (a is decimal && b is TimeSpan)
                {
                    dtstack.Push(new TimeSpan((long)(((TimeSpan)b).Ticks * (Decimal)a)));
                }
                else if (a is decimal && b is decimal)
                {
                    dtstack.Push((Decimal)a * (Decimal)b);
                }
                else
                {
                    dtstack.Push(b);
                    dtstack.Push(a);
                }
            }
            UpdateStackBox();
        }

        private void DivideButton_Click(object sender, RoutedEventArgs e)
        {
            if (dtstack.Count > 1)
            {
                var a = dtstack.Pop();
                var b = dtstack.Pop();
                if (a is TimeSpan && b is TimeSpan)
                {
                    dtstack.Push(((Decimal)((TimeSpan)b).Ticks) / ((Decimal)((TimeSpan)a).Ticks));
                }
                else if (a is decimal && b is TimeSpan && (Decimal)a != 0)
                {
                    dtstack.Push(new TimeSpan((long)(((TimeSpan)b).Ticks / (Decimal)a)));
                }
                else if (a is TimeSpan && b is decimal && (Decimal)b != 0)
                {
                    dtstack.Push(new TimeSpan((long)(((TimeSpan)a).Ticks / (Decimal)b)));
                }
                else if (a is decimal && b is decimal && (decimal)a != 0)
                {
                    dtstack.Push((Decimal)b / (Decimal)a);
                }
                else
                {
                    dtstack.Push(b);
                    dtstack.Push(a);
                }
            }
            UpdateStackBox();
        }


        private void UpdateStackBox()
        {
            this.StackBox.Items.Clear();

            foreach (object d in dtstack)
            {
                StackBox.Items.Add(d.ToString());
            }

            if (dtstack.Count > 0)
            {
                AnswerBox.Text = dtstack.Peek().ToString();
            }
            else
            {
                AnswerBox.Text = string.Empty;
            }
        }

        private void NegateButton_OnClick(object sender, RoutedEventArgs e)
        {
            if (dtstack.Count > 0)
            {
                if (dtstack.Peek() is decimal)
                {
                    dtstack.Push(-(decimal)dtstack.Pop());
                }
                else if (dtstack.Peek() is TimeSpan)
                {
                    dtstack.Push(-(TimeSpan)dtstack.Pop());
                }
                UpdateStackBox();
            }
        }
    }
}

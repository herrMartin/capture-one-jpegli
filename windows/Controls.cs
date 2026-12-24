// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Globalization;

// The text box remains the exact input. Only pointer drags on the rail snap.
internal sealed class IntField : TextBox {
    readonly int min,max;
    public Action<int> Changed;
    int value;
    public int Value {
        get{return value;}
        set {
            int v=Math.Max(min,Math.Min(max,value));
            if(v!=this.value){this.value=v;if(Changed!=null)Changed(v);}
            if(Text!=v.ToString())Text=v.ToString();
        }
    }
    public IntField(int n,int low,int high){
        SetResourceReference(StyleProperty,typeof(TextBox));min=low;max=high;Value=n;Height=41;FontSize=21;TextAlignment=TextAlignment.Center;
        TextChanged+=delegate{
            int v;
            if(int.TryParse(Text,NumberStyles.None,CultureInfo.InvariantCulture,out v)&&v>=min&&v<=max){
                ClearValue(BorderBrushProperty);
                if(value!=v){value=v;if(Changed!=null)Changed(v);}
            }else BorderBrush=Brushes.Orange;
        };
        LostKeyboardFocus+=delegate{Value=value;};
        GotKeyboardFocus+=delegate{SelectAll();};
        PreviewMouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){if(!IsKeyboardFocusWithin){Focus();e.Handled=true;}};
        PreviewKeyDown+=delegate(object s,KeyEventArgs e){
            if(e.Key==Key.Enter){Value=value;SelectAll();}
            else if(e.Key==Key.Up||e.Key==Key.Down){Value=value+(e.Key==Key.Up?1:-1);SelectAll();}
            else return;
            e.Handled=true;
        };
    }
}

internal sealed class Rail : FrameworkElement {
    static readonly int[] presets={1080,1440,1920,2048,2560,2880,3840,5120,6144,7680,8192};
    static readonly Brush pink=new SolidColorBrush(Color.FromRgb(255,33,132));
    static readonly Typeface type=new Typeface("Segoe UI Semibold");
    readonly IntField field;
    readonly bool size;
    int[] stops;
    public int Maximum{get{return stops[stops.Length-1];}}
    public Rail(IntField input,int min,int max,bool dimensions=false){
        field=input;size=dimensions;Height=size?68:38;Focusable=true;Cursor=Cursors.Hand;
        stops=new[]{min,max};if(size)SetRange(max);
        field.Changed+=delegate{InvalidateVisual();};
        IsKeyboardFocusedChanged+=delegate{InvalidateVisual();};
        IsEnabledChanged+=delegate{Opacity=IsEnabled?1:.48;};
    }
    public void SetRange(int max){
        stops=new[]{1}.Concat(presets.Where(n=>n<max)).Concat(new[]{max}).Distinct().ToArray();
        InvalidateVisual();
    }
    double Pad{get{return size?34:12;}}
    double Step{get{return Math.Max(1,ActualWidth-2*Pad)/Math.Max(1,stops.Length-1);}}
    double Position(int v){
        int i=0;
        while(i+1<stops.Length && v>stops[i+1])i++;
        if(i+1>=stops.Length)return i;
        return i+(double)(v-stops[i])/(stops[i+1]-stops[i]);
    }
    internal int ValueAt(double x,bool label){
        double pos=Math.Max(0,Math.Min(stops.Length-1,(x-Pad)/Step));
        int nearest=(int)Math.Round(pos);
        if(stops.Length==1 || pos==stops.Length-1 || (size&&(label||Math.Abs(nearest-pos)*Step<=8)))return stops[nearest];
        int i=(int)pos;
        return (int)Math.Round(stops[i]+(pos-i)*(stops[i+1]-stops[i]));
    }
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
        double y=size?18:ActualHeight/2,x=Pad+Step*Position(field.Value);
        dc.DrawRoundedRectangle(Brushes.DimGray,null,new Rect(Pad,y-3.5,Math.Max(0,ActualWidth-2*Pad),7),4,4);
        dc.DrawRoundedRectangle(pink,null,new Rect(Pad,y-3.5,Math.Max(0,x-Pad),7),4,4);
        if(size){
            for(int i=0;i<stops.Length;i++){
                double tick=Pad+i*Step;
                dc.DrawEllipse(Brushes.White,null,new Point(tick,y),4,4);
                var label=new FormattedText(stops[i].ToString(),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                    type,18,field.Value==stops[i]?pink:Brushes.White,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawText(label,new Point(tick-label.Width/2,34));
            }
        }
        dc.DrawEllipse(Brushes.White,IsKeyboardFocused?new Pen(pink,3):null,new Point(x,y),11,11);
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){
        base.OnMouseLeftButtonDown(e);Focus();CaptureMouse();
        var p=e.GetPosition(this);field.Value=ValueAt(p.X,size&&p.Y>=32);e.Handled=true;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed)field.Value=ValueAt(e.GetPosition(this).X,false);
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){ReleaseMouseCapture();base.OnMouseLeftButtonUp(e);}
    protected override void OnKeyDown(KeyEventArgs e){
        switch(e.Key){
            case Key.Left:case Key.Down:field.Value--;break;
            case Key.Right:case Key.Up:field.Value=Math.Min(Maximum,field.Value+1);break;
            case Key.Home:field.Value=stops[0];break;
            case Key.End:field.Value=Maximum;break;
            case Key.PageUp:field.Value=stops.Where(v=>v>field.Value).DefaultIfEmpty(Maximum).First();break;
            case Key.PageDown:field.Value=stops.Where(v=>v<field.Value).DefaultIfEmpty(stops[0]).Last();break;
            default:base.OnKeyDown(e);return;
        }
        e.Handled=true;
    }
}

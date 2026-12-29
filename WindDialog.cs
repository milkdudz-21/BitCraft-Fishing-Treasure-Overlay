internal sealed class WindDialog : Form {
 internal readonly NumericUpDown Bearing = new(){Maximum=359,Increment=1};
 internal readonly NumericUpDown Boost = new(){Minimum=5,Maximum=100,Increment=5};
 internal int Direction=-1;
 internal WindDialog(int bearing,int bonus){
  Text="Wind routing"; Font=new Font("Segoe UI",10);
  FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterParent;
  MaximizeBox=MinimizeBox=false;ClientSize=new Size(352,418);
  void Put(Control c,int x,int y,int w,int h){
   c.SetBounds(x,y,w,h);Controls.Add(c);
  }
  void LabelAt(string text,int y,int width=324){
   Put(new Label{Text=text,TextAlign=ContentAlignment.MiddleCenter},14,y,width,27);
  }
  LabelAt("Match where the wind is blowing TO",9);
  var directions=new[]{"N","NE","E","SE","S","SW","W","NW"};
  var arrow=new Label{Font=new Font("Segoe UI Symbol",22),TextAlign=ContentAlignment.MiddleCenter,ForeColor=Theme.Signal};
  Put(arrow,131,91,90,44);
  var buttons=new List<Button>();
  for(int i=0;i<8;i++){
   int angle=45*i;
   var button=new Button{Text=directions[i]};
   button.Click+=(_,_)=>Bearing.Value=angle;
   Put(button,131+101*Math.Sign(Math.Round(Math.Sin(i*Math.PI/4),2)),91-49*Math.Sign(Math.Round(Math.Cos(i*Math.PI/4),2)),90,44);
   buttons.Add(button);
  }
  LabelAt("Bearing (0° N, 90° E)",198,195);
  LabelAt("Tailwind gain (%)",234,195);
  Put(Bearing,221,199,96,29);Put(Boost,221,235,96,29);
  LabelAt("Estimated gain at full tailwind",280);
  var off=new Button{Text="Distance only",DialogResult=DialogResult.OK};
  var apply=new Button{Text="Manual",DialogResult=DialogResult.OK};
  apply.Click+=(_,_)=>Direction=(int)Bearing.Value;
  Put(off,30,357,141,38);Put(apply,181,357,141,38);
  var auto=new Button{Text="Automatic  ·  Map wind",DialogResult=DialogResult.OK};
  auto.Click+=(_,_)=>Direction=-2;
  Put(auto,30,308,292,38);
  AcceptButton=auto;Theme.Window(this);
  foreach(var n in new[]{Bearing,Boost}){n.BackColor=Theme.Field;n.ForeColor=Theme.Ink;}
  void RefreshArrow(){
   int i=(int)Math.Round((double)Bearing.Value/45)%8;
   arrow.Text="↑↗→↘↓↙←↖"[i].ToString();
   for(int j=0;j<8;j++)buttons[j].BackColor=i==j?Theme.Hover:Theme.Field;
  }
  Bearing.ValueChanged+=(_,_)=>RefreshArrow();
  Bearing.Value=Math.Max(0,bearing);Boost.Value=bonus;RefreshArrow();
 }
}

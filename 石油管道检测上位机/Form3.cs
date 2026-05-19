using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics.Eventing.Reader;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;

namespace 石油管道检测上位机
{
    public partial class Form3 : Form
    {
        double Y_SuoXiaoBeiShu = 1;//记录波形峰值缩小倍数，让峰尖始终保持在屏幕3/4处
        int MouseLocationX = 0;
        int MouseLocationY = 0;
        int X_SuoFang = -10;
        int X1;
        int Y_Zhou_Y2;
        int Y_Zhou_Y1;

        int X_Zhou_Y1;
        int X_Zhou_X2;
        int X_Zhou_Y2;
        double douMax;
        double douMin;
        Boolean showWare = false;
        PointF[] CPoints_YuanTu = new PointF[5];
        double[] Point_YuanTu = new double[5];

        int LfreqIndex = 0;
        int LfreqCount = 160;    //工频采样数量
        int HOffset = 0;
        int xOffset;
        int yOffset;
        SolidBrush sBrush = new SolidBrush(Color.Black); //标尺颜色
        Pen staffPen = new Pen(Color.Black);             //标尺字体
        Pen lfreqPen = new Pen(Color.Blue, 1);              //工频波形颜色
        Pen hfreqPen = new Pen(Color.Red, 1);            //高频波形颜色
        bool firstYuanTu = false;

        double Y_SuoXiaoBeiShu_FFT;//Dim Y_SuoXiaoBeiShu As Double '记录波形峰值缩小倍数，让峰尖始终保持在屏幕3/4处
        int X_BeiShu_FFT; //Dim X_BeiShu As Int16
        int X1_FFT;//Dim X1 As Integer
        int Y_Zhou_Y1_FFT;
        int Y_Zhou_Y2_FFT;//Dim Y_Zhou_Y2 As Integer
        int X_Zhou_Y1_FFT;//Dim X_Zhou_Y1 As Int16
        int X_Zhou_X2_FFT; //Dim X_Zhou_X2 As Integer
        int X_Zhou_Y2_FFT;//Dim X_Zhou_Y2 As Integer  
        PointF[] CPoints_FFT = new PointF[5];
        double[] Point_FFT = new double[5];

        double douMax_FFT;

        bool firstFFT = false;

        private Timer timer;

        bool mousemove = false;


        private BufferedGraphics bufferedGraphics;
        private BufferedGraphicsContext bufferedGraphicsContext;

        public void setPoint(double[] point_y, double[] point_fft, string txt)
        {
            Point_YuanTu = point_y;
            Point_FFT = point_fft;

            // Y_SuoXiaoBeiShu = 10;  //已知值可以设置固定倍数
            CPoints_YuanTu = new PointF[Point_YuanTu.Length];
            CPoints_FFT = new PointF[Point_FFT.Length];

            douMax = 0;

            for (int i = 0; i < Point_YuanTu.Length; i++)
            {
                if (Point_YuanTu[i] < douMin)
                {
                    douMin = Point_YuanTu[i];
                }
                if (douMax < Point_YuanTu[i])
                    douMax = Point_YuanTu[i];
            }

            douMax_FFT = 0;

            for (int i = 0; i < Point_FFT.Length; i++)
            {
                if (douMax_FFT < Point_FFT[i]) douMax_FFT = Point_FFT[i];
            }

            {
                showWare = false;
                panel1.Invalidate();
            }
            txt = txt.Replace("\r\n", "  ");
            this.richTextBox1.Text = txt;
        }

        private async void PaintCuve(Panel panel, Graphics g)
        {
            try
            {
                // if (mousemove == true)
                {
                    xOffset = panel.AutoScrollPosition.X;// '获取滚动在x轴方向偏移距离
                    yOffset = panel.AutoScrollPosition.Y;// '获取滚动在y轴方向偏移距离

                    g.TranslateTransform(panel.AutoScrollPosition.X, panel.AutoScrollPosition.Y);
                    staffPen.Color = Color.Black;
                    staffPen.Width = 1;

                    Int32 i = 0;//Dim i As Int32 = 0
                                //
                                //labScrollH.Top =Y_Zhou_Y2*2+ yOffset+100;
                                //   Y_Zhou_Y1 = labScrollH.Top;

                    for (i = Y_Zhou_Y2; i >= Y_Zhou_Y1; i--)
                    {
                        Int32 k = (Int32)((Y_Zhou_Y2 + yOffset - i) * Y_SuoXiaoBeiShu);
                        if (k % 100 == 0)
                        {
                            g.DrawString(string.Format(Math.Floor((Y_Zhou_Y2 + yOffset - i + Y_Zhou_Y1) * Y_SuoXiaoBeiShu).ToString("0.##")), Font, sBrush, xOffset + 10, i);
                            g.DrawLine(staffPen, 10 + xOffset, i, 10 + xOffset + 20, i);
                        }
                    }

                    Double QuXianDanWeiShiJian = 0;
                    Double BianChiDanWeiShiJian = 0;
                    Double AA = 1;
                    if (X_SuoFang == 0)
                    {
                        QuXianDanWeiShiJian = 1;
                        BianChiDanWeiShiJian = 1;
                    }
                    else if (X_SuoFang > 0)
                    {
                        QuXianDanWeiShiJian = X_SuoFang;
                        BianChiDanWeiShiJian = AA / Math.Abs(X_SuoFang);
                    }
                    else if (X_SuoFang < 0)
                    {
                        QuXianDanWeiShiJian = AA / Math.Abs(X_SuoFang);
                        BianChiDanWeiShiJian = Math.Abs(X_SuoFang);
                    }

                    int kkk = 0;

                    if (QuXianDanWeiShiJian > 1)
                        kkk = (int)(X_Zhou_X2 * QuXianDanWeiShiJian * 2);
                    else
                        kkk = X_Zhou_X2 * 2;

                    g.DrawLine(staffPen, X1 + xOffset, X_Zhou_Y1 + yOffset, kkk + xOffset + 60, X_Zhou_Y2 + yOffset);

                    labScrollW.Left = kkk + xOffset + 60;
                    labScrollH.Top = 20000;




                    for (i = 0; i < kkk + 50;)
                    {
                        if (i == 0)
                        {
                            //  '画Y轴线
                            g.DrawLine(staffPen, 10, 10, 10, Y_Zhou_Y2);

                        }
                        // 画X轴标尺
                        if ((i % 10 == 0) && (i % 50 != 0))
                        {
                            g.DrawLine(staffPen, 10 + i + xOffset, Y_Zhou_Y2 - 8, 10 + i + xOffset, Y_Zhou_Y2);
                        }
                        else if (i % 50 == 0)//画凸起
                        {
                            g.DrawLine(staffPen, 10 + i + xOffset, Y_Zhou_Y2 - 15, 10 + i + xOffset, Y_Zhou_Y2);
                            g.DrawString(string.Format((i * BianChiDanWeiShiJian).ToString("0.###")), Font, sBrush, 10 + i, Y_Zhou_Y2 + 5);
                        }
                        else
                        {
                            g.DrawLine(staffPen, 10 + i + xOffset, Y_Zhou_Y2 - 5, 10 + i + xOffset, Y_Zhou_Y2);

                        }
                        i = i + 5;
                    }
                    Int32 x, y;

                    for (i = 0; i < X_Zhou_X2; i++)
                    {
                        x = Convert.ToInt32(i * QuXianDanWeiShiJian + X1 + xOffset);
                        y = Convert.ToInt32(X_Zhou_Y2 - (Point_YuanTu[i] / Y_SuoXiaoBeiShu) + yOffset + Y_Zhou_Y1);
                        CPoints_YuanTu[i] = new PointF(x, y);

                    }
                    // if (LfreqIndex == LfreqCount - 2)
                    g.DrawCurve(lfreqPen, CPoints_YuanTu);

                }

                {

                    g.DrawLine(staffPen, MouseLocationX, 0, MouseLocationX, panel1.Height);
                    mousemove = false;
                }
            }
            catch { }
        }

        private async void PaintFFT(Panel panel, Graphics g)
        {
            try
            {
                xOffset = panel.AutoScrollPosition.X;// '获取滚动在x轴方向偏移距离
                yOffset = panel.AutoScrollPosition.Y;// '获取滚动在y轴方向偏移距离

                {
                    g.TranslateTransform(panel.AutoScrollPosition.X, panel.AutoScrollPosition.Y);
                    staffPen.Color = Color.Black;
                    staffPen.Width = 1;

                    Int32 i = 0;//Dim i As Int32 = 0        
                    for (i = Y_Zhou_Y2_FFT; i >= Y_Zhou_Y1_FFT; i--)
                    {
                        Int32 k = (Int32)((Y_Zhou_Y2_FFT + yOffset - i) * Y_SuoXiaoBeiShu_FFT);
                        if (k % 100 == 0)
                        {
                            g.DrawString(string.Format(Math.Floor((Y_Zhou_Y2_FFT + yOffset - i) * Y_SuoXiaoBeiShu_FFT).ToString("0.##")), Font, sBrush, xOffset + 10, i);
                            g.DrawLine(staffPen, 10 + xOffset, i, 10 + xOffset + 20, i);
                        }
                    }

                    Double QuXianDanWeiShiJian = 0;
                    Double BianChiDanWeiShiJian = 0;
                    Double AA = 1;
                    if (X_BeiShu_FFT == 0)
                    {
                        QuXianDanWeiShiJian = 1;
                        BianChiDanWeiShiJian = 1;
                    }
                    else if (X_BeiShu_FFT > 0)
                    {
                        QuXianDanWeiShiJian = X_BeiShu_FFT;
                        BianChiDanWeiShiJian = AA / Math.Abs(X_BeiShu_FFT);
                    }
                    else if (X_BeiShu_FFT < 0)
                    {
                        QuXianDanWeiShiJian = AA / Math.Abs(X_BeiShu_FFT);
                        BianChiDanWeiShiJian = Math.Abs(X_BeiShu_FFT);
                    }

                    int kkk = 0;

                    if (QuXianDanWeiShiJian > 1)
                        kkk = (int)(X_Zhou_X2_FFT * QuXianDanWeiShiJian * 2);
                    else
                        kkk = X_Zhou_X2_FFT * 2;

                    g.DrawLine(staffPen, X1_FFT + xOffset, X_Zhou_Y1_FFT + yOffset, kkk + xOffset + 60, X_Zhou_Y2_FFT + yOffset);
                    labScroll2.Left = kkk + xOffset + 60;
                    for (i = 0; i < kkk + 50;)
                    {
                        if (i == 0)
                        {
                            //  '画x轴线
                            g.DrawLine(staffPen, 10, 10, 10, Y_Zhou_Y2_FFT);

                        }
                        // 画X轴标尺
                        if ((i % 10 == 0) && (i % 50 != 0))
                        {
                            g.DrawLine(staffPen, 10 + i + xOffset, Y_Zhou_Y2_FFT - 8, 10 + i + xOffset, Y_Zhou_Y2_FFT);
                        }
                        else if (i % 50 == 0)//画凸起
                        {
                            g.DrawLine(staffPen, 10 + i + xOffset, Y_Zhou_Y2_FFT - 15, 10 + i + xOffset, Y_Zhou_Y2_FFT);
                            g.DrawString(string.Format((i * BianChiDanWeiShiJian).ToString("0.###")), Font, sBrush, 10 + i, Y_Zhou_Y2_FFT + 5);
                        }
                        else
                        {
                            g.DrawLine(staffPen, 10 + i + xOffset, Y_Zhou_Y2_FFT - 5, 10 + i + xOffset, Y_Zhou_Y2_FFT);

                        }
                        i = i + 5;
                    }
                    Int32 x, y;

                    for (i = 0; i < X_Zhou_X2_FFT; i++)
                    {
                        x = Convert.ToInt32(i * QuXianDanWeiShiJian + X1_FFT + xOffset);
                        y = Convert.ToInt32(X_Zhou_Y2_FFT - (Point_FFT[i] / Y_SuoXiaoBeiShu_FFT) + yOffset + Y_Zhou_Y1_FFT);
                        CPoints_FFT[i] = new PointF(x, y);

                    }
                    // if (LfreqIndex == LfreqCount - 2)
                    g.DrawCurve(lfreqPen, CPoints_FFT);
                }
            }
            catch { }
        }


        public Form3()
        {
            InitializeComponent();
            this.SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                        ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint,
                        true);//开启双缓冲
            this.DoubleBuffered = true;

            this.UpdateStyles();

            //bufferedGraphicsContext = BufferedGraphicsManager.Current;
            //bufferedGraphics = bufferedGraphicsContext.Allocate(this.panel1.CreateGraphics(), this.panel1.ClientRectangle);


            this.panel1.MouseWheel += new MouseEventHandler(panel1_MouseWheel);

            //timer = new Timer();
            //timer.Interval = 500; // 500毫秒
            //timer.Tick += Timer_Tick;          

        }
        private void panel1_MouseWheel(object sender, MouseEventArgs e)
        {
            //// 检查滚动的方向
            //if (e.Delta > 0)
            //{
            //    // 向上滚动
            //    System.Diagnostics.Trace.WriteLine("向上滚动");
            //}
            //else
            //{
            //    // 向下滚动
            //    System.Diagnostics.Trace.WriteLine("向下滚动");
            //}
            panel1.Invalidate();//刷新显示
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            // 鼠标停止移动后，进行绘图操作
            // 在这里调用绘图相关的函数，如Repaint()
            timer.Stop();
            panel1.Invalidate();
        }

        private void Form2_Load(object sender, EventArgs e)
        {

        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {
            if (firstYuanTu == false)
            {
                labScrollW.Text = "";
                firstYuanTu = true;
                X1 = 10;
                X_SuoFang = 1;
                if (douMin < 0)
                    Y_Zhou_Y1 = (int)Math.Ceiling((douMin));                   //最小值为负数的需要将波形往上抬至屏幕0点
                else
                    Y_Zhou_Y1 = 0;//(int)douMin;


                Y_Zhou_Y2 = this.panel1.Height - 40;// + (int)(douMax- douMin);
                X_Zhou_Y1 = Y_Zhou_Y2;
                X_Zhou_Y2 = this.panel1.Height - 40;// + (int)(douMax - douMin);
                X_Zhou_X2 = CPoints_YuanTu.Length;
                Y_SuoXiaoBeiShu = ((int)(douMax - douMin)) / ((this.panel1.Height) * 0.8);
                //Y_SuoXiaoBeiShu = (douMax) / ((this.panel1.Height - 40 - 10) * 0.95);
                if (Y_SuoXiaoBeiShu <= 0)
                    Y_SuoXiaoBeiShu = 1;
                Y_SuoXiaoBeiShu = Math.Ceiling(Y_SuoXiaoBeiShu);
            }
            PaintCuve(panel1, e.Graphics);
        }

        private void panel1_Click(object sender, EventArgs e)
        {
            this.panel1.Focus();
            MouseEventArgs Mouse_e = (MouseEventArgs)e;
            ////点鼠标右键,return 
            if (Mouse_e.Button == MouseButtons.Right)
            {
                if (radioButton1.Checked == true)
                    X_SuoFang = X_SuoFang - 2;
                else if (radioButton2.Checked == true)
                    Y_SuoXiaoBeiShu -= 2;
                else
                {
                    //Y_Zhou_Y1 -= 10;
                    // X_Zhou_Y1 = Y_Zhou_Y2;
                }
                panel1.Invalidate();//刷新显示
            }
            //左键双击放大
            if (Mouse_e.Button == MouseButtons.Left)
            {
                if (radioButton1.Checked == true)
                    X_SuoFang = X_SuoFang + 2;
                else if (radioButton2.Checked == true)
                    Y_SuoXiaoBeiShu += 2;
                else
                {
                    //  Y_Zhou_Y1 += 10;
                    // X_Zhou_Y1 = Y_Zhou_Y2;
                }
                panel1.Invalidate();//刷新显示
            }
        }

        private void panel2_Paint(object sender, PaintEventArgs e)
        {
            if (firstFFT == false)
            {
                firstFFT = true;
                labScroll2.Text = "";
                X1_FFT = 10;
                X_BeiShu_FFT = 1;
                Y_Zhou_Y1_FFT = 0;//(int)douMin;
                Y_Zhou_Y2_FFT = this.panel1.Height - 120;
                X_Zhou_Y1_FFT = Y_Zhou_Y2;
                X_Zhou_Y2_FFT = this.panel1.Height - 120;
                X_Zhou_X2_FFT = CPoints_YuanTu.Length;
                Y_SuoXiaoBeiShu_FFT = (douMax_FFT) / ((this.panel2.Height - 100 - 10) * 0.75);
                if (Y_SuoXiaoBeiShu_FFT <= 0)
                    Y_SuoXiaoBeiShu_FFT = 1;
                Y_SuoXiaoBeiShu_FFT = Math.Ceiling(Y_SuoXiaoBeiShu_FFT);
            }
            PaintFFT(panel2, e.Graphics);

        }

        private void panel2_Click(object sender, EventArgs e)
        {
            this.panel2.Focus();
            MouseEventArgs Mouse_e = (MouseEventArgs)e;
            ////点鼠标右键,return 
            if (Mouse_e.Button == MouseButtons.Right)
            {
                X_BeiShu_FFT = X_BeiShu_FFT - 2;
                panel2.Invalidate();//刷新显示
            }
            //左键双击放大
            if (Mouse_e.Button == MouseButtons.Left)
            {
                X_BeiShu_FFT = X_BeiShu_FFT + 2;
                panel2.Invalidate();//刷新显示
            }
        }
        private void panel1_Scroll(object sender, ScrollEventArgs e)
        {
            panel1.Invalidate();//刷新显示

        }
        private void panel1_MouseMove(object sender, MouseEventArgs e)
        {
            //  System.Diagnostics.Debug.WriteLine(e.Locatio, e.Location.Y.ToString());
            // 只有在鼠标移动超过5个像素时，才考虑更新绘图逻辑MouseLocationY
            if (Math.Abs(e.Location.X - MouseLocationX) > 5 || Math.Abs(e.Location.Y - Location.Y) > 5)
            {
                //mousemove = true;
                //MouseLocationX = e.Location.X;
                //MouseLocationY = e.Location.Y;
                //panel1.Invalidate();//刷新显示
                // 当鼠标移动时，重置计时器
                //timer.Stop();
                //timer.Start();
                // 进行绘图更新

                // DrawLine(panel1, bufferedGraphics);
            }


        }

        private void DrawLine(Panel panel, BufferedGraphics g)
        {
            try
            {

                //if (mousemove == true)
                {
                    xOffset = panel.AutoScrollPosition.X;// '获取滚动在x轴方向偏移距离
                    yOffset = panel.AutoScrollPosition.Y;// '获取滚动在y轴方向偏移距离

                    // g.TranslateTransform(panel.AutoScrollPosition.X, panel.AutoScrollPosition.Y);
                    bufferedGraphics = bufferedGraphicsContext.Allocate(panel.CreateGraphics(), panel.ClientRectangle);
                    bufferedGraphics.Graphics.TranslateTransform(panel.AutoScrollPosition.X, panel.AutoScrollPosition.Y);

                    staffPen.Color = Color.Black;
                    staffPen.Width = 1;
                }
                if (bufferedGraphics == null) return;

                {

                    bufferedGraphics.Graphics.DrawLine(staffPen, MouseLocationX, 0, MouseLocationX, panel1.Height);
                    bufferedGraphics.Render(this.panel1.CreateGraphics()); // 渲染到窗体上
                    mousemove = false;
                }
            }
            catch { }
        }
        private void panel1_MouseHover(object sender, EventArgs e)
        {
            System.Diagnostics.Trace.WriteLine("鼠标悬停");
        }
    }
}

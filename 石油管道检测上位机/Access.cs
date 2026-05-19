using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Data;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace 石油管道检测上位机
{
    class Access
    {

        OleDbConnection oleDb;//
                              //= new OleDbConnection(@"Provider=Microsoft.ACE.OLEDB.12.0;
                              // Data Source=E:\bak\MyWork\乾坤园\原购置管理\原购置管理\bin\Debug\YuanGouZhi.mdb"); 
                              //public static Access()
                              //{
                              //    //oleDb.Open(); //利用oleDb中的组件open函数打开数据库
                              //}
        public static string connectionString;

        public static DataTable Get(string sql) //获取数据
        {
            using (OleDbConnection oleDb = new OleDbConnection(connectionString))
            {
                OleDbDataAdapter dbDataAdapter = new OleDbDataAdapter(sql, oleDb); //创建适配对象
                DataTable dt = new DataTable();  //新建表对象
                dbDataAdapter.Fill(dt);     //用适配对象填充表对象
                return dt;
            }
        }

        public static bool Delete(string sql)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();  //, ='" +  + "'               
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }

        /// <summary>
        /// 子节点表添加
        /// </summary>
        /// <param name="NodeID"></param>
        /// <param name="NodeType"></param>
        /// <param name="WakeUpTime"></param>
        /// <param name="workmode"></param>
        /// <param name="min"></param>
        /// <param name="max"></param>
        /// <param name="wavewidth"></param>
        /// <param name="gain"></param>
        /// <param name="adcvalue"></param>
        /// <param name="gata1beign"></param>
        /// <param name="gate1end"></param>
        /// <param name="gate2begin"></param>
        /// <param name="gate2end"></param>
        /// <param name="EEorE"></param>
        /// <param name="waveshowbegin"></param>
        /// <param name="VEC"></param>
        /// <returns></returns>
        public static bool T_NodeItemAdd(string NodeID, string cbosensorType, string min,
              string max, string wavewidth, string gain, string adcvalue, string gata1beign, string gate1end,
              string gate2begin, string gate2end, string EEorE, string waveshowbegin, string VEC, string SersorID)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();
                    string sql = "insert into T_NodeItem ( NodeID,SensorType,min1,max1,wavewidth,gain,adcvalue," +
                        " gata1beign,gate1end,gate2begin,gate2end,EEorE,waveshowbegin,VEC,sensorID ) values " +
                        "('" + NodeID + "','" + cbosensorType + "'," +
                        " '" + min + "','" + max + "','" + wavewidth + "' ,'" + gain + "' ,'" + adcvalue + "' ," +
                        " '" + gata1beign + "' ,'" + gate1end + "' ,'" + gate2begin + "' ,'" + gate2end + "' ," +
                        " '" + EEorE + "' ,'" + waveshowbegin + "' ,'" + VEC + "','" + SersorID + "' )";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }

        /// <summary>
        /// 主节点添加
        /// </summary>
        /// <returns></returns>
        public static bool T_MasterAdd(string MasterID, string NodeID, string NodeType, string TypeID,string WakeUpTime,string sensorUpdatatime,string version,string workmode)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();
                    string sql = "insert into T_Master ( MasterID,NodeID,NodeType,TypeID,WakeUpTime,sensorUpdatatime,version,workmode) values " +
                        "('" + MasterID + "','" + NodeID + "' ,'" + NodeType + "' ,'" + TypeID + "','"+ WakeUpTime  + "','"+ sensorUpdatatime + "' ,'"+ version+ "','"+ workmode + "')";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }

        public static bool T_MasterUpdata(string MasterID, string NodeID, string NodeType, string TypeID, string WakeUpTime, string sensorUpdatatime,string version, string workmode)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();

                    //string sql = "insert into T_Master ( MasterID,NodeID,NodeType,TypeID,WakeUpTime,sensorUpdatatime,version) values " +
                    //    "('" + MasterID + "','" + NodeID + "' ,'" + NodeType + "' ,'" + TypeID + "','" + WakeUpTime + "','" + sensorUpdatatime + "' )";

                    string sql = "update T_Master set " +
                              " NodeType='"+ NodeType  + "' , TypeID='"+ TypeID + "'  , WakeUpTime='"+ WakeUpTime + "', version='"+ version + "' , workmode='" + workmode + "' ,sensorUpdatatime='"+ sensorUpdatatime + "'" + 
                              " where MasterID='"+ MasterID + "' and NodeID='"+ NodeID + "'";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }


        public static bool T_MasterUpdataVersion(string MasterID,string version)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();

                    //string sql = "insert into T_Master ( MasterID,NodeID,NodeType,TypeID,WakeUpTime,sensorUpdatatime,version) values " +
                    //    "('" + MasterID + "','" + NodeID + "' ,'" + NodeType + "' ,'" + TypeID + "','" + WakeUpTime + "','" + sensorUpdatatime + "' )";

                    string sql = "update T_Master set " +
                              "  version='" + version + "'" +
                              " where MasterID='" + MasterID + "'";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }



        public static bool T_MasterDel(string MasterID, string NodeID)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();  //, ='" +  + "'
                    string sql = "delete from  T_Master  " +
                    " where MasterID='"+ MasterID + "' and NodeID='" + NodeID + "' ";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }


        public static bool T_NodeItemUpdate(string NodeID, string cbosensorType, string min,
              string max, string wavewidth, string gain, string adcvalue, string gata1beign, string gate1end,
              string gate2begin, string gate2end, string EEorE, string waveshowbegin, string VEC, string SersorID)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
            {
                oleDb.Open();  //, ='" +  + "'
                string sql = "update T_NodeItem set " +
                    " min1='" + min + "' ,max1 ='" + max + "' ,wavewidth ='" + wavewidth + "'  " +   
                " ,gain ='" + gain + "' , adcvalue='" + adcvalue + "' , gata1beign='" + gata1beign + "',gate1end ='" + gate1end + "'" +                  
                " ,gate2begin ='" + gate2begin + "', gate2end='" + gate2end + "', EEorE='" + EEorE + "',waveshowbegin ='" + waveshowbegin + "'" +
                " ,VEC ='" + VEC + "'  " +
                " where NodeID='" + NodeID + "' and sensorID='"+ SersorID + "'  and SensorType='" + cbosensorType + "'";
                OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }

        public static bool T_NodeItemDel(string NodeID,string sensorID,string SensorType) 
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
            {
                oleDb.Open();  //, ='" +  + "'
                string sql = "delete from  T_NodeItem  " +
                " where NodeID='" + NodeID + "' and sensorID= '"+ sensorID + "' and SensorType='" + SensorType +"'";
                OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                return i > 0;
            }
            }
            catch (Exception e)
            {

                return false;
            }
        }
        public static bool T_commLog(string time, string parsing, string txt,string NodeID)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();  //, ='" +  + "'

                    string sql = "insert into T_commLog (times,logs,parsing,NodeID) values ('" + time + "' ,'" + txt + "','" + parsing + "','" + NodeID + "' ) ";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e) {

                return false;
            }
        }

        public static bool T_NodemonitorAdd(string NodeID)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();
                    string sql = "insert into T_Nodemonitor ( NodeID ) values " +
                        "('" + NodeID + "')";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public static bool T_NodemonitorUpdata(string NodeID,string times,string values,string logs)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open(); //NodeID, times,values,logs
                   // string sql = "update T_Nodemonitor set times='"+ times + "',values='"+ values + "',logs='"+ logs + "'  where NodeID='" + NodeID + "'";
                    string sql = "update T_Nodemonitor set times='" + times + "',values1='"+ values + "', logs='"+ logs + "'  where NodeID='" + NodeID + "'";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception ex)
            {
                return false;
            }
        }


        public static bool T_NodemonitorDel(string NodeID)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();  //, ='" +  + "'
                    string sql = "delete from  T_Nodemonitor  " +
                    " where NodeID='" + NodeID + "' ";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }

        public static bool T_StandardAdd(string thickness, string min,
             string max, string wavewidth, string gain, string adcvalue, string gata1beign, string gate1end,
             string gate2begin, string gate2end, string EEorE, string waveshowbegin, string VEC)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();
                    string sql = "insert into T_Standard ( thickness,min1,max1,wavewidth,gain,adcvalue," +
                        " gata1beign,gate1end,gate2begin,gate2end,EEorE,waveshowbegin,VEC ) values " +
                        "('" + thickness + "', '" + min + "','" + max + "','" + wavewidth + "' ,'" + gain + "' ,'" + adcvalue + "' ," +
                        " '" + gata1beign + "' ,'" + gate1end + "' ,'" + gate2begin + "' ,'" + gate2end + "' ," +
                        " '" + EEorE + "' ,'" + waveshowbegin + "' ,'" + VEC + "' )";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }

        public static bool T_StandardUpdata(string thickness, string min,
             string max, string wavewidth, string gain, string adcvalue, string gata1beign, string gate1end,
             string gate2begin, string gate2end, string EEorE, string waveshowbegin, string VEC)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();
                    string sql = " update T_Standard set " +
                        " min1='" + min + "',max1='" + max + "',wavewidth= '" + wavewidth + "',gain='" + gain + "',adcvalue='" + adcvalue + "' " +
                        " ,gata1beign='" + gata1beign + "',gate1end='" + gate1end + "' "+
                        " ,gate2begin='" + gate2begin + "',gate2end='" + gate2end + "' "+
                        " ,EEorE='" + EEorE + "',waveshowbegin='" + waveshowbegin + "',VEC ='" + VEC + "'  " +
                        " where thickness  ='" + thickness + "' " ;
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }

        public static bool T_StandardDel(string thickness)
        {
            try
            {
                using (OleDbConnection oleDb = new OleDbConnection(connectionString))
                {
                    oleDb.Open();  //, ='" +  + "'
                    string sql = "delete from  T_Standard  " +
                     " where thickness  ='" + thickness + "' ";
                    OleDbCommand oleDbCommand = new OleDbCommand(sql, oleDb);
                    int i = oleDbCommand.ExecuteNonQuery(); //返回被修改的数目
                    return i > 0;
                }
            }
            catch (Exception e)
            {

                return false;
            }
        }

    }
}

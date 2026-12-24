using System;
using RestaurantVirtualTraining.Training.BrothPreparation;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // Freeze both print jobs at settlement. Repositioning the paper must never change its contents.
    public sealed class OrderReceipt
    {
        public readonly string Id, Front, Kitchen;
        public readonly int Table;
        public readonly BrothOrderDefinition Item;
        public readonly bool Assisted;
        public readonly string Amount;

        public OrderReceipt(string id, int table, BrothOrderDefinition item, bool assisted, decimal price,
            string payment, DateTime time,string storeName)
        {
            Id = id;
            Table = table;
            Item = item;
            Assisted = assisted;
            Amount = price.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            var staff = assisted ? "001 前台" : "顾客自助";
            var place = table == 0 ? "打包" : $"{table:00} 桌";
            var channel = assisted ? "吧台代点" : "扫码点单";
            const string rule = "------------------------------------\n";
            Front = $"<align=center><b><size=135%>{storeName}</size></b>\n" +
                (table == 0 ? "打包" : "堂食") + "结账单   /   " + channel + "\n</align>" + rule +
                $"单号 {id}   人数 1   {place}\n" +
                "预结 0    反结 0    补打 0\n" +
                $"开台人员  {staff}\n结账人员  {staff}\n结账时间  {time:yyyy-MM-dd HH:mm:ss}\n" + rule +
                "品名<pos=44%>数量<pos=60%>单价<pos=81%>小计\n" +
                $"{item.DisplayName}<pos=47%>1<pos=59%>{Amount}<pos=80%>{Amount}\n" +
                $"  标准份 · {item.MeatLabel}\n" + rule +
                $"消费合计<pos=76%>{Amount}\n<b>应收<pos=76%>{Amount}</b>\n{payment}<pos=76%>{Amount}\n" +
                rule + "<align=center>模拟结账 · 谢谢光临</align>";
            Kitchen = "<align=center><b><size=130%>厨房总控</size></b>\n</align>" +
                $"<b>牌号   {(table == 0 ? place : "一楼大厅 " + place)}</b>\n" +
                $"下单人员   {staff}\n就餐人数   1\n打印时间   {time:MM-dd HH:mm}\n" +
                "--------------------------\n品项<pos=80%>数量\n" +
                $"<b><size=114%>{item.DisplayName}<pos=84%>1</size></b>\n" +
                $"{item.FlavorLabel}料包 · {item.MeatLabel}\n标准配菜 · 番茄两片\n" +
                "--------------------------\n商品总数  1\n" +
                $"<b>{id}    {place}</b>";
        }
    }
}

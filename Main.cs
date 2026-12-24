using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

class Shop:Form {
    Color mint=Color.FromArgb(210,246,231),accent=Color.FromArgb(112,178,175);
    string user="",role="",fio="",search="",category="Все категории",client="";
    int sort;
    bool Staff {get{return role=="Администратор"||role=="Менеджер";}}
    bool Admin {get{return role=="Администратор";}}
    Dictionary<string,int> cart=new Dictionary<string,int>();
    Dictionary<string,Image> images=new Dictionary<string,Image>();
    Panel body;
    static string Money(string value){return (long.Parse(value)/100m).ToString("N2")+" ₽";}
    static string Day(DateTime date){return date.ToString("yyyy-MM-dd");}
    bool Ask(string s){return MessageBox.Show(this,s,"Подтверждение",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
    void Warn(string s){MessageBox.Show(this,s,"Предупреждение",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    void Info(string s){MessageBox.Show(this,s,"Информация",MessageBoxButtons.OK,MessageBoxIcon.Information);}
    static void Error(Exception e){MessageBox.Show("Операция не выполнена. "+e.Message,"Ошибка",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    T Put<T>(Control parent,T c,int x,int y,int w,int h) where T:Control{
        c.SetBounds(x,y,w,h);parent.Controls.Add(c);return c;
    }
    Label L(Control p,string t,int x,int y,int w,int h=30,float size=11,bool bold=false){
        return Put(p,new Label{Text=t,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Calibri",size,bold?FontStyle.Bold:FontStyle.Regular)},x,y,w,h);
    }
    Button B(Control p,string t,int x,int y,int w,Action action,bool main=false){
        var b=Put(p,new Button{Text=t,BackColor=main?accent:Color.White,FlatStyle=FlatStyle.Flat},x,y,w,35);
        b.FlatAppearance.BorderColor=accent;b.Click+=(s,e)=>action();return b;
    }
    ComboBox Combo(Control p,string[] values,int x,int y,int w,int selected=0){
        var c=Put(p,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},x,y,w,30);
        c.Items.AddRange(values);if(values.Length>0)c.SelectedIndex=selected;return c;
    }
    void Pic(Control p,string path,int x,int y,int w,int h){
        if(!File.Exists(path))path="picture.png";
        if(!images.ContainsKey(path))images[path]=Image.FromFile(path);
        Put(p,new PictureBox{Image=images[path],SizeMode=PictureBoxSizeMode.Zoom},x,y,w,h);
    }
    void Clear(Control p){while(p.Controls.Count>0)p.Controls[0].Dispose();}
    void Page(string title,Action back=null){
        SuspendLayout();AcceptButton=null;Clear(this);Text="Косметик-Про — "+title;
        var top=Put(this,new Panel{BackColor=mint},0,0,1040,78);
        Pic(top,"logo.png",12,4,126,70);L(top,title,152,8,388,60,21,true);
        L(top,fio+"\n"+role,545,8,272,60);
        if(back!=null)B(top,"Назад",820,21,92,back);
        if(role!="")B(top,"Выйти",922,21,96,Logout);
        body=Put(this,new Panel{AutoScroll=true},0,80,1040,ClientSize.Height-80);
        ResumeLayout();
    }
    void Logout(){
        if(cart.Count>0&&!Ask("Выйти и очистить корзину?"))return;
        cart.Clear();search=user=fio=role=client="";category="Все категории";sort=0;Login();
    }
    void Login(){
        Page("Вход в систему");
        Pic(body,"logo.png",338,32,364,146);
        L(body,"Логин",353,198,325,35,14,true);
        var login=Put(body,new TextBox{MaxLength=60},354,240,332,30);
        AcceptButton=B(body,"Войти",354,290,332,delegate{
            if(!Identify(login.Text.Trim())){Warn("Логин не найден. Проверьте написание или войдите как гость.");return;}
            Catalog();
        },true);
        B(body,"Войти как гость",354,338,332,delegate{role="Гость";Catalog();});
        ActiveControl=login;
    }
    bool Identify(string name){
        var r=Db.Q("select id,fio,role from people where login="+Db.Str(name)).FirstOrDefault();
        if(r==null)return false;
        user=client=r[0];fio=r[1];role=r[2];return true;
    }
    void Catalog(){
        Page("Каталог");
        L(body,"Поиск по названию",16,1,210);L(body,"Категория",244,1,218);L(body,"Сортировка",485,1,190);
        var find=Put(body,new TextBox{Text=search},16,34,214,29);
        var cats=new[]{"Все категории"}.Concat(Db.Q("select name from categories").Select(r=>r[0])).ToArray();
        var filter=Combo(body,cats,244,34,226,Array.IndexOf(cats,category));
        var order=Combo(body,new[]{"По умолчанию","Сначала дешевле","Сначала дороже"},485,34,190,sort);
        Button basket=null;
        if(user!="")basket=B(body,"Корзина ("+cart.Values.Sum()+")",698,28,155,Cart,true);
        if(Staff)B(body,"Заказы",869,28,145,Orders);
        var list=Put(body,new Panel{AutoScroll=true},0,78,1038,body.Height-80);
        Action refresh=delegate{
            list.SuspendLayout();list.AutoScrollPosition=Point.Empty;Clear(list);int y=0;
            foreach(var m in Db.Q("select * from goods order by "+new[]{"id","base,id","base desc,id"}[sort])){
                if((category!=cats[0]&&category!=m[3])||m[1].IndexOf(search,StringComparison.CurrentCultureIgnoreCase)<0)continue;
                var variants=Db.Q("select id,variant,qty,price from positions where model="+m[0]+" order by id");
                int total=variants.Sum(r=>int.Parse(r[2]));
                var card=Put(list,new Panel{BackColor=total<=3?Color.FromArgb(255,128,128):Color.White,BorderStyle=BorderStyle.FixedSingle},16,y,990,204);
                Pic(card,Path.Combine("Images",m[5]),10,12,164,176);
                L(card,m[1],190,6,476,34,16,true);
                L(card,m[3]+"   /   "+m[4]+"   •   "+m[2],190,42,486,28,11,true);
                L(card,m[6].Replace("шт..","шт."),190,70,480,66);
                L(card,m[7],190,137,478,59);
                L(card,"от "+Money(m[8])+"     Всего "+total+" шт.",685,7,300,32,13,true);
                var variant=Combo(card,variants.Select(r=>r[1]+"   ·   "+r[2]+" шт.").ToArray(),685,46,285);
                var detail=L(card,"",685,76,293,62);
                var count=Put(card,new TextBox{Text="1",Visible=user!=""},685,151,64,28);
                var add=B(card,"В корзину",762,146,208,delegate{
                    var v=variants[variant.SelectedIndex];int n,old;cart.TryGetValue(v[0],out old);
                    if(!int.TryParse(count.Text,out n)||n<1||n>int.Parse(v[2])-old){Warn("Введите целое количество от 1 до "+(int.Parse(v[2])-old)+". В корзине уже "+old+" шт.");return;}
                    cart[v[0]]=old+n;basket.Text="Корзина ("+cart.Values.Sum()+")";
                },true);
                add.Visible=user!="";
                Action update=delegate{
                    var v=variants[variant.SelectedIndex];add.Enabled=count.Enabled=v[2]!="0";
                    detail.Text=Money(v[3])+"   •   "+v[2]+" шт."+(add.Enabled?"":"\nНедоступно для заказа");
                };
                variant.SelectedIndexChanged+=(s,e)=>update();update();y+=214;
            }
            if(y==0)L(list,"Нет совпадений. Измените запрос или категорию.",20,12,650);
            list.ResumeLayout();
        };
        find.TextChanged+=(s,e)=>{search=find.Text.Trim();refresh();};
        filter.SelectedIndexChanged+=(s,e)=>{category=filter.Text;refresh();};
        order.SelectedIndexChanged+=(s,e)=>{sort=order.SelectedIndex;refresh();};refresh();
    }
    void Cart(){
        if(user=="")return;
        Page(Staff?"Добавление заказа":"Корзина",Catalog);
        if(Staff){
            var people=Db.Q("select id,fio from people where role='Авторизованный пользователь' or id="+user+" order by fio");
            L(body,"Покупатель",18,16,120);
            var who=Combo(body,people.Select(p=>p[1]).ToArray(),145,18,375,people.FindIndex(p=>p[0]==client));
            who.SelectedIndexChanged+=(s,e)=>client=people[who.SelectedIndex][0];
        }
        if(cart.Count==0){L(body,"Корзина пуста. Вернитесь в каталог и выберите товар.",20,84,750);return;}
        var prices=new Dictionary<string,string>();long sum=0;int y=75;
        var sc=Put(body,new Panel{AutoScroll=true},0,y,1038,body.Height-y-85);y=0;
        foreach(var entry in cart){
            string key=entry.Key;var r=Db.Q("select * from positions where id="+key).Single();
            prices[key]=r[6];long line=long.Parse(r[6])*entry.Value;sum+=line;
            L(sc,r[2]+"   •   "+r[3]+"   •   "+r[4]+"\n"+Money(r[6])+" за шт.     Доступно "+r[5]+" шт.",18,y,430,68);
            var qty=Put(sc,new TextBox{Text=entry.Value.ToString()},456,y+21,64,28);
            B(sc,"Изменить",530,y+16,114,delegate{
                int n;if(!int.TryParse(qty.Text,out n)||n<1||n>int.Parse(r[5])){Warn("Введите целое количество от 1 до "+r[5]+".");return;}
                cart[key]=n;Cart();
            });
            L(sc,Money(line.ToString()),668,y+18,172,32,13,true);
            B(sc,"Удалить",856,y+16,130,delegate{if(Ask("Убрать позицию из корзины?")){cart.Remove(key);Cart();}});
            y+=78;
        }
        int bottom=body.Height-64;
        L(body,"Итого   "+Money(sum.ToString()),18,bottom,450,40,16,true);
        B(body,"Подтвердить заказ",740,bottom,260,delegate{
            if(sc.Controls.OfType<TextBox>().Select(t=>t.Text).SequenceEqual(cart.Values.Select(v=>v.ToString()))==false){Warn("Сначала примените изменения количества кнопкой «Изменить».");return;}
            try{
                string id=Db.Buy(client,cart,prices);cart.Clear();client=user;Info("Заказ № "+id+" сохранён.");
                if(Staff)Orders();else Catalog();
            }catch(Exception e){Error(e);Cart();}
        },true);
    }
    void Orders(){
        if(!Staff)return;
        Page("Заказы",Catalog);
        B(body,"Добавить заказ",18,14,195,delegate{if(cart.Count==0){Info("Добавьте товары в корзину, затем выберите покупателя в корзине.");Catalog();}else Cart();},true);
        int y=66;
        foreach(var r in Db.Q("select o.id,day,fio,sum(i.qty*i.price) from orders o join people p on p.id=o.client join items i on i.ord=o.id group by o.id order by o.id desc")){
            var line=Put(body,new Panel{BackColor=mint},18,y,984,55);
            L(line,"№ "+r[0],12,12,70);L(line,DateTime.Parse(r[1]).ToString("dd.MM.yyyy"),86,12,120);
            L(line,r[2],212,12,340);L(line,Money(r[3]),554,12,147,30,12,true);
            B(line,"Состав",712,10,120,()=>Details(r[0]));
            B(line,"Удалить",848,10,120,()=>Delete(r[0]));y+=62;
        }
    }
    void Delete(string id){
        if(Staff&&Ask("Удалить заказ № "+id+" и вернуть товары на склад?")){
            Db.Q("delete from orders where id="+id);Orders();
        }
    }
    void Details(string id){
        if(!Staff)return;
        Page("Заказ № "+id,Orders);
        var head=Db.Q("select fio,day from people join orders on people.id=client where orders.id="+id).Single();
        L(body,head[0],20,14,435,35,14,true);
        var date=Put(body,new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd.MM.yyyy",Value=DateTime.Parse(head[1]),Enabled=Admin},465,19,170,30);
        if(Admin)B(body,"Сохранить дату",654,15,175,delegate{Db.Q("update orders set day='"+Day(date.Value)+"' where id="+id);Orders();},true);
        var lines=Db.Q("select p.name,p.maker,p.variant,i.qty,i.price,i.sku from items i join positions p on p.id=i.sku where ord="+id);
        int y=80;long sum=0;
        foreach(var r in lines){
            long line=long.Parse(r[4])*int.Parse(r[3]);sum+=line;
            L(body,r[0]+"   •   "+r[1]+"   •   "+r[2],20,y,460,55);
            L(body,r[3]+" шт. × "+Money(r[4])+" = "+Money(line.ToString()),486,y,330,55,12,true);
            if(Admin)B(body,"Удалить строку",824,y+10,164,delegate{
                if(lines.Count==1){Delete(id);return;}
                if(Ask("Удалить строку и вернуть товар на склад?")){
                    Db.Atomic(delegate{
                        Db.Q("delete from items where ord="+id+" and sku="+r[5]);
                        if(Db.One("select count(*) from items where ord="+id)=="0")throw new Exception("Состав изменился. Откройте заказ повторно.");
                    });Details(id);
                }
            });y+=64;
        }
        L(body,"Итого   "+Money(sum.ToString()),20,y+20,580,40,17,true);
    }
    Shop(){
        Font=new Font("Calibri",11);BackColor=Color.White;ForeColor=Color.Black;
        ClientSize=new Size(1040,Math.Min(720,Screen.PrimaryScreen.WorkingArea.Height-45));
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        Icon=new Icon("app.ico");Login();
    }
    [STAThread] static void Main(string[] args){
        Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
        System.Globalization.CultureInfo.CurrentCulture=new System.Globalization.CultureInfo("ru-RU");
        Application.EnableVisualStyles();Application.ThreadException+=(s,e)=>Error(e.Exception);
        if(args.Length>0&&args[0]=="--test"){Db.Open(true);new Shop().Test();return;}
        try{Db.Open(false);if(args.Length==0)Application.Run(new Shop());}catch(Exception e){if(args.Length>0)throw;Error(e);}
    }
    void Test(){
        Action<string> shot=name=>{Opacity=0;Show();Application.DoEvents();PerformLayout();using(var b=new Bitmap(Width,Height)){DrawToBitmap(b,new Rectangle(Point.Empty,Size));b.Save(name+".png");}};
        if(Identify("unknown")||!Identify("client01")||Staff)throw new Exception();
        Catalog();shot("catalog");search="Крем комфорт";Catalog();shot("price");search="Помада";category="Декоративная косметика";sort=2;Catalog();shot("low");
        var cards=body.Controls.OfType<Panel>().Single().Controls.OfType<Panel>().ToArray();
        if(cards.Length!=7||cards.Count(c=>c.BackColor==Color.FromArgb(255,128,128))!=3)
            throw new Exception("Ошибка фильтра или подсветки.");
        category="Все категории";search="";sort=0;cart["1"]=2;Cart();shot("basket");
        if(!Identify("manager1")||!Staff||Admin||!Identify("admin")||!Admin)throw new Exception();
        Orders();shot("orders");Details("3");shot("details");
        if(Db.One("select count(*) from items i join stock s on s.id=i.sku where ord=3 and i.price=77000 and s.price=81000")!="1")throw new Exception();var prices=new Dictionary<string,string>{{"1","49000"},{"2","61250"}};
        foreach(int invalid in new[]{0,-1}){cart["1"]=invalid;try{Db.Buy(user,cart,prices);}catch{} }cart["1"]=2;cart["2"]=99999;
        try{Db.Buy(user,cart,prices);}catch{}
        if(Db.One("select qty from stock where id=1")!="18"||Db.One("select count(*) from orders")!="15")throw new Exception();
        cart.Remove("2");
        prices["1"]="1";
        try{Db.Buy(user,cart,prices);}catch{}
        if(Db.One("select count(*) from orders")!="15")throw new Exception("Цена не проверена.");
        prices["1"]="49000";
        var id=Db.Buy(user,cart,prices);
        if(Db.One("select qty from stock where id=1")!="16")throw new Exception();
        Db.Q("delete from orders where id="+id);
        if(Db.One("select qty from stock where id=1")!="18"||Db.Q("pragma foreign_key_check").Count!=0)throw new Exception();
        File.WriteAllText("test.txt",Db.One("select (select count(*) from models)||','||(select count(*) from stock)||','||(select count(*) from users)||','||(select count(*) from orders)||','||(select count(*) from items)"));
    }
}






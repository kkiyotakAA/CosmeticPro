using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
static class Db {
    const string lib="winsqlite3.dll";
    static IntPtr db;
    [DllImport(lib,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int sqlite3_open16(string file,out IntPtr d);
    [DllImport(lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_errmsg16(IntPtr d);
    [DllImport(lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_exec(IntPtr d,byte[] sql,Callback cb,IntPtr p,IntPtr error);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Callback(IntPtr p,int n,IntPtr vals,IntPtr names);
    static string Read(IntPtr a,int i){
        var p=Marshal.ReadIntPtr(a,i*IntPtr.Size);
        if(p==IntPtr.Zero)return "";
        int n=0;while(Marshal.ReadByte(p,n)!=0)n++;
        byte[] b=new byte[n];Marshal.Copy(p,b,0,n);
        return System.Text.Encoding.UTF8.GetString(b);
    }
    public static List<string[]> Q(string sql){
        var result=new List<string[]>();
        Callback cb=(p,n,v,k)=>{result.Add(Enumerable.Range(0,n).Select(i=>Read(v,i)).ToArray());return 0;};
        if(sqlite3_exec(db,System.Text.Encoding.UTF8.GetBytes(sql+"\0"),cb,IntPtr.Zero,IntPtr.Zero)!=0)
            throw new Exception(Marshal.PtrToStringUni(sqlite3_errmsg16(db)));
        return result;
    }
    public static string One(string sql){return Q(sql).First()[0];}
    public static string Str(string s){return "'"+s.Replace("'","''")+"'";}
    public static void Atomic(Action action){
        Q("begin immediate");
        try{action();Q("commit");}catch{Q("rollback");throw;}
    }
    public static void Open(bool test){
        if(sqlite3_open16(test?":memory:":"Cosmetic.db",out db)!=0)throw new Exception("Проверьте доступ к папке приложения.");
        Q("pragma foreign_keys=on;pragma busy_timeout=3000;");
        Atomic(delegate{
            if(One("select count(*) from sqlite_master where name='users'")=="0")
                Q(File.ReadAllText("schema.sql")+"\n"+File.ReadAllText("seed.sql"));
        });
    }
    public static string Buy(string client,Dictionary<string,int> cart,Dictionary<string,string> prices){
        string id="";
        Atomic(delegate{
            if(cart.Count==0)throw new Exception("Добавьте товар в корзину.");
            Q("insert into orders(day,client) values( "+Str(DateTime.Today.ToString("yyyy-MM-dd"))+","+int.Parse(client)+")");
            id=One("select last_insert_rowid()");
            foreach(var pair in cart){
                int sku=int.Parse(pair.Key),n=pair.Value;
                var row=Q("select qty,price from stock where id="+sku).Single();
                if(n<1||n>int.Parse(row[0]))throw new Exception("Количество недоступно. Проверьте остаток в корзине.");
                if(prices[pair.Key]!=row[1])throw new Exception("Цена изменилась. Проверьте новый итог и подтвердите заказ снова.");
                Q("insert into items values("+id+","+sku+","+n+","+row[1]+");update stock set qty=qty-"+n+" where id="+sku);
            }
        });
        return id;
    }
}


$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
function Quote-Value($v) { "'" + $v.Replace("'","''") + "'" }
function Get-Copecks($v) { [int]([decimal]$v * 100) }
& {
foreach($u in Import-Csv Data/u.csv){
$a=($u.psobject.Properties.Value|ForEach-Object {Quote-Value $_}) -join ','
"insert into users values(null,$a);"
}
foreach($v in Import-Csv Data/v.csv){"insert into variants values(null,$(Quote-Value $v.'Вариант исполнения')); "}
foreach($p in Import-Csv Data/p.csv){
$c=Quote-Value $p.Категория
$b=Quote-Value $p.Подкатегория
$m=Quote-Value $p.Производство
"insert or ignore into categories values(null,$c);
insert or ignore into makers values(null,$m);
insert or ignore into subcategories values(null,(select id from categories where name=$c),$b);
insert into models values(null,(select id from subcategories where name=$b and category=(select id from categories where name=$c)),$(Quote-Value $p.Изображение),$(Quote-Value $p.'Наименование товара'),(select id from makers where name=$m),$(Quote-Value $p.Описание),$(Quote-Value $p.Состав),$(Get-Copecks $p.Цена));"
}
foreach($s in Import-Csv Data/s.csv){
"insert into stock values(null,(select id from goods where name=$(Quote-Value $s.'Наименование товара') and maker=$(Quote-Value $s.Производство)),(select id from variants where name=$(Quote-Value $s.'Вариант исполнения')),$($s.'Количество доступное для заказа'),$(Get-Copecks $s.'Цена варианта'));"
}
foreach($o in Import-Csv Data/o.csv){
$n=[int]$o.'Номер заказа'
"insert into orders values($n,'$($o.'Дата заказа')',(select id from people where fio=$(Quote-Value $o.ФИО))) on conflict(id) do nothing;
insert into items values($n,(select id from positions where name=$(Quote-Value $o.'Наименование товара') and maker=$(Quote-Value $o.Производство) and variant=$(Quote-Value $o.'Вариант исполнения')),$($o.Количество),$(Get-Copecks $o.'Цена за единицу'));"
}
} | Set-Content seed.sql -Encoding UTF8

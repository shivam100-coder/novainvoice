const assert=require('node:assert/strict'),fs=require('node:fs')
const html=fs.readFileSync('index.html','utf8')
assert(fs.readFileSync('NovaInvoice-Setup-x64.exe').includes(Buffer.from(html)))
const document={querySelector:()=>({}),querySelectorAll:()=>[]},scrollTo=()=>{},localStorage={getItem(k){return this[k]??null},setItem(k,v){this[k]=v}}
eval(html.split('<script>')[1].split('</script>')[0]+ `
assert(main.innerHTML.includes('Save profile'))
db.biz={name:'Business'}
doc=fresh()
assert.equal(doc.no,101)
doc.lines=[{...blank(),title:'A',rate:118,tax:18}]
doc.mode='Inclusive'
assert.equal(totals(doc).base,10000)
assert.equal(totals(doc).tax,1800)
doc.mode='Exclusive'
assert.equal(totals(doc).total,13924)
doc.mode='No GST'
assert.equal(totals(doc).total,11800)
doc.lines.push({...blank(),rate:100,qty:1.5,disc:10})
doc.extra=2
doc.paid=5
assert.equal(totals(doc).balance,25000)
db.bills.push(doc)
assert(save())
load()
assert.equal(nextNo(),102)
assert.equal(db.bills[0].lines.length,2)
backupView()
assert(main.innerHTML.includes("download('Nova-'"))
const views=new Map()
document.querySelector=k=>{
 if(!views.has(k))views.set(k,{value:'',parentNode:{parentNode:{}},style:{},querySelector:()=>null,offsetHeight:350})
 return views.get(k)
}
for(const size of ['A4','A5','Letter','80mm','58mm']){
 shown=db.bills[0]
 $('#size').value=size
 preview()
 assert($('#paper').innerHTML.includes('Invoice')||$('#paper').innerHTML.includes('invoice'))
 assert($('#paper').innerHTML.includes('₹255.00'))
}
doc.biz.logo='data:image/png;base64,TEST'
assert.deepEqual(unpack(pack(db)),JSON.parse(JSON.stringify(db)))
const checkEvents=()=>{for(const m of main.innerHTML.matchAll(/on\\w+="([^"]+)"/g))new Function(m[1])}
checkEvents()
historyView()
checkEvents()
directory('item')
checkEvents()
console.log('passed')
`)

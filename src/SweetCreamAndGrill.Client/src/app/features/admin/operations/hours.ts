import {Component,afterNextRender,computed,signal} from '@angular/core';
import {MatSlideToggleModule} from '@angular/material/slide-toggle';
import {LucidePlus,LucideTrash2,LucideCopy,LucidePencil} from '@lucide/angular';
import {firstValueFrom} from 'rxjs';
import {Schedule} from '../../../core/models/contracts';
import {Field,Ops,Value} from './shared';
import {AdminPageHeader} from '../presentation';
import {CopyHoursDialog} from './copy-hours';
import {Weekly,weekdays,dayNames,overnight,weekProblem} from './week-draft';

type Special=Schedule['special'][number];
const times:Field[]=[{key:'isClosed',label:'Closed all day',type:'checkbox'},{key:'openingTime',label:'Opening time',type:'time',step:60},{key:'closingTime',label:'Closing time',type:'time',step:60}];
function serialized(v:Value,original?:string|null){const t=String(v??'');return !t?null:original?.slice(0,5)===t?original:t.length===5?t+':00':t;}
const blank=(dayOfWeek:number):Weekly=>({dayOfWeek,isClosed:false,openingTime:null,closingTime:null});
const fingerprint=(rows:Weekly[])=>JSON.stringify(rows.map(r=>[r.dayOfWeek,r.isClosed,r.openingTime,r.closingTime]).sort());

@Component({imports:[AdminPageHeader,MatSlideToggleModule,LucidePlus,LucideTrash2,LucideCopy,LucidePencil],styleUrl:'./hours.scss',templateUrl:'./hours.html'})
export class HoursPage extends Ops {
  readonly days=dayNames; readonly weekdays=weekdays; readonly overnight=overnight;
  readonly week=signal<Weekly[]>([]); readonly specials=signal<Special[]>([]); readonly loaded=signal(false);
  private readonly original=signal<Weekly[]>([]); private readonly remembered=new Map<number,Weekly[]>();
  private readonly base='admin/restaurant/';
  readonly dirty=computed(()=>fingerprint(this.week())!==fingerprint(this.original()));
  readonly problem=computed(()=>weekProblem(this.week()));
  readonly groups=computed(()=>dayNames.map((_,d)=>this.week().filter(w=>w.dayOfWeek===d&&!w.isClosed)));
  constructor(){super();afterNextRender(()=>this.refresh());}
  refresh(){void this.run(async()=>{if(this.dirty()&&!await this.confirm('Discard weekly draft?','Reload the persisted schedule.',{cancelLabel:'Keep Editing',confirmLabel:'Discard Draft',severity:'warning',icon:'warning'}))return;await this.read();});}
  private async read(){const [w,s]=await Promise.all([this.get<Weekly[]>(this.base+'opening-hours'),this.get<Special[]>(this.base+'special-hours')]);this.original.set(w);this.reset();this.specials.set(s);this.loaded.set(true);}
  private reset(){this.remembered.clear();this.week.set(this.original().slice());}
  private replace(day:number,rows:Weekly[]){this.week.update(w=>[...w.filter(x=>x.dayOfWeek!==day),...rows]);}
  toggle(day:number,open:boolean){if(open){this.replace(day,this.remembered.get(day)??[blank(day)]);}else{this.remembered.set(day,this.groups()[day]);this.replace(day,[{...blank(day),isClosed:true}]);}}
  add(day:number){this.week.update(w=>[...w,blank(day)]);}
  remove(row:Weekly){this.week.update(w=>w.filter(x=>x!==row));}
  update(row:Weekly,key:'openingTime'|'closingTime',value:string){this.week.update(w=>w.map(x=>x===row?{...row,[key]:serialized(value,row[key])}:x));}
  copy(day:number){void this.run(async()=>{const targets=await firstValueFrom(this.dialog.open(CopyHoursDialog,{data:day,width:'28rem',maxWidth:'95vw'}).afterClosed());if(!targets?.length||!this.active())return;const source=this.week().filter(x=>x.dayOfWeek===day);for(const target of targets){this.remembered.delete(target);this.replace(target,source.map(x=>({...x,dayOfWeek:target})));}});}
  discard(){void this.run(async()=>{if(await this.confirm('Discard weekly changes?','Restore the last loaded weekly schedule. Special dates are not affected.',{cancelLabel:'Keep Editing',confirmLabel:'Discard Changes',severity:'warning',icon:'warning'}))this.reset();});}
  save(){if(!this.loaded()||!this.dirty()||this.problem())return;void this.run(async()=>{await this.guardSnapshot(this.base+'opening-hours',this.original());await this.write('PUT',this.base+'opening-hours',{hours:this.week()});await this.read();this.ctx.load(true);this.message.set('Weekly schedule saved.');});}
  special(s?:Special){void this.run(async()=>{
    const path=this.base+'special-hours';
    const saved=await this.edit({title:s?'Edit special date':'Add special date',fields:[{key:'date',label:'Local date',type:'date',required:true},...times,{key:'description',label:'Description',length:500}],values:s?{...s,openingTime:s.openingTime?.slice(0,5)??null,closingTime:s.closingTime?.slice(0,5)??null}:{},save:async v=>{
      if(s)await this.guardSnapshot(path,this.specials());
      await this.write(s?'PUT':'POST',path+(s?'/'+s.id:''),{date:v['date'],description:v['description'],isClosed:!!v['isClosed'],openingTime:v['isClosed']?null:serialized(v['openingTime'],s?.openingTime),closingTime:v['isClosed']?null:serialized(v['closingTime'],s?.closingTime)});
    }});
    if(saved){this.specials.set(await this.get<Special[]>(path));this.ctx.load(true);}
  });}
  del(s:Special){void this.run(async()=>{if(await this.confirm('Delete special period?',s.date,{severity:'danger',icon:'trash'})){await this.guardSnapshot(this.base+'special-hours',this.specials());await this.write('DELETE',this.base+'special-hours/'+s.id,null);this.specials.set(await this.get<Special[]>(this.base+'special-hours'));this.ctx.load(true);}});}
}

import {Component,Injectable,afterNextRender,computed,inject,signal} from '@angular/core';
import {CurrencyPipe} from '@angular/common';
import {ActivatedRoute,RouterLink} from '@angular/router';
import {FormBuilder,ReactiveFormsModule} from '@angular/forms';
import {auditTime,merge,timer} from 'rxjs';
import {LucideRefreshCw,LucideBell,LucideClock,LucideClipboardList,LucideTruck,LucideShoppingBag,LucideCheck,LucideUtensils,LucideCalendar,LucideSearch,LucideEye} from '@lucide/angular';
import {range} from './shared';
import {AdminPageHeader,AdminStatusIndicator} from '../presentation';
import {OperatorNotifications,Report} from '../portal-data';
import {Page} from '../../../core/models/contracts';
import {stages,payments} from '../../customer/orders/order-models';
import {problem} from '../catalogue/api';
import {Row,Detail,refundStates} from './order-presenter';
import {OrderOps} from './order-action';
import {LiveOrderCard} from './live-order-card';
export {refundStates,type Refund} from './order-presenter';
import {AuthState} from '../../../core/services/auth';
@Injectable({providedIn:'root'})class HistoryDraft {value?:{filter:Record<string,string>;page:number};constructor(){inject(AuthState).ended.subscribe(()=>this.value=undefined);}}
@Component({imports:[RouterLink,ReactiveFormsModule,CurrencyPipe,LiveOrderCard,AdminPageHeader,AdminStatusIndicator,LucideRefreshCw,LucideBell,LucideClock,LucideClipboardList,LucideTruck,LucideShoppingBag,LucideCheck,LucideUtensils,LucideCalendar,LucideSearch,LucideEye],styleUrl:'./order-workspace.scss',templateUrl:'./orders.html'})
export class Orders extends OrderOps {
 readonly notices=inject(OperatorNotifications);readonly history=inject(ActivatedRoute).snapshot.routeConfig?.path==='orders/history';readonly stages=stages;readonly payments=payments;
 readonly filters=inject(FormBuilder).nonNullable.group({number:'',customer:'',status:'',type:'',payment:'',scheduled:'',from:'',to:'',sort:'CreatedAtUtc',descending:'true'});readonly applied=signal(this.filters.getRawValue());readonly page=signal(1);private memory=inject(HistoryDraft);
 readonly data=signal<Page<Row>|null>(null);readonly totals=signal<(Report&{upcoming:number})|null>(null);readonly completed=signal<number|null>(null);readonly selected=signal<Detail|null>(null);readonly synced=signal('');readonly loading=signal(true);private fetching=false;private queued=false;private seq=0;readonly sound=signal(false);private audio?:AudioContext;
 readonly connection=computed(()=>({connected:'Connected',connecting:'Connecting',reconnecting:'Reconnecting',stopped:'Disconnected'}[this.notices.hub.connectionState()]));
 readonly metrics=computed(()=>{const t=this.totals();return [['2','New orders',t?.pending],['3','Accepted',t?.accepted],['4','Preparing',t?.preparing],['5','Ready',t?.readyForCollection],['6','Out for delivery',t?.outForDelivery],['upcoming','Upcoming',t?.upcoming],['7','Completed',this.completed()]] as const;});
 constructor(){super();if(this.history&&this.memory.value){this.filters.patchValue(this.memory.value.filter);this.applied.set(this.filters.getRawValue());this.page.set(this.memory.value.page);}afterNextRender(()=>{void this.load();const s=merge(this.notices.invalidate,timer(30000,30000)).pipe(auditTime(350)).subscribe(()=>void this.load());const a=this.notices.hub.notifications.subscribe(e=>{if(e.eventType==='NewOrderReceived'&&this.sound())this.tone();});this.destroy.onDestroy(()=>{s.unsubscribe();a.unsubscribe();void this.audio?.close();});});}
 async test(){try{this.audio??=new AudioContext();await this.audio.resume();this.tone();}catch{this.sound.set(false);this.message.set('Audio unavailable. Visual notifications remain active.');}}
 tone(){const a=this.audio;if(a?.state!=='running')return;const o=a.createOscillator(),g=a.createGain();g.gain.setValueAtTime(.035,a.currentTime);g.gain.exponentialRampToValueAtTime(.001,a.currentTime+.16);o.connect(g);g.connect(a.destination);o.start();o.stop(a.currentTime+.18);o.onended=()=>{o.disconnect();g.disconnect();};}
 filter(){const f=this.filters.getRawValue();if(f.from&&f.to&&f.from>f.to){this.message.set('Choose an end date on or after the start date.');return;}this.applied.set(f);this.page.set(1);this.change();}turn(d:number){this.page.update(p=>p+d);this.change();}private change(){++this.seq;this.selected.set(null);this.data.set(null);if(this.history)this.memory.value={filter:this.applied(),page:this.page()};void this.load();
}
 reset(){this.filters.reset();this.filter();}pick(key:string){this.filters.patchValue({scheduled:key==='upcoming'?'upcoming':'',status:key==='upcoming'?'':key});this.filter();
}
 async review(row:Row){await this.run(async()=>{const d=await this.get<Detail>('admin/orders/'+row.id);if(this.active()&&this.data()?.items.some(r=>r.id===row.id))this.selected.set(d);});}
 async act(a:string){const d=this.selected();if(!d)return;await this.run(async()=>{try{await this.command(d,a);}finally{this.selected.set(null);await this.load();}});
}
 async load(){if(!this.active())return;if(this.fetching){this.queued=true;return;}this.fetching=true;this.loading.set(true);const seq=this.seq;try{const f=this.applied();const p:Record<string,string|number>={page:this.page(),pageSize:20};for(const [k,v] of Object.entries(f))if(v&&k!=='from'&&k!=='to'&&(k!=='customer'||this.auth.isAdmin()))p[k]=v;const zone=this.ctx.availability()?.timeZoneId;if(f.from)p['from']=range(f.from,zone);if(f.to)p['to']=range(f.to,zone,true);if(f.scheduled){if(f.scheduled==='upcoming'){p['requestedFrom']=new Date().toISOString();p['scheduled']='true';}if(f.scheduled!=='false'){p['sort']='RequestedFulfillmentAtUtc';p['descending']='false';}}
 const reportParams:Record<string,string>=this.history?(f.from&&f.to?{period:'custom',from:f.from,through:f.to}:{period:'today'}):{};
 const [rows,stats,done]=await Promise.all([this.get<Page<Row>>('admin/orders'+(!this.history&&f.status!=='7'?'/live':''),p),this.get<Report&{upcoming:number}>('admin/dashboard/'+(this.history&&this.auth.isAdmin()?'summary':'operations'),reportParams).catch(()=>null),this.history?null:this.get<Page<Row>>('admin/orders',{status:7,page:1,pageSize:1}).catch(()=>null)]);
 if(seq===this.seq&&this.active()){this.data.set(rows);this.totals.set(stats);this.completed.set(done?.totalCount??null);this.synced.set(this.time(new Date().toISOString()));this.message.set('');if(this.selected()&&!this.busy())this.selected.set(null);}}
 catch(e){if(seq===this.seq){this.data.set(null);this.totals.set(null);this.completed.set(null);this.message.set(problem(e));}}finally{this.fetching=false;this.loading.set(false);if(this.queued){this.queued=false;void this.load();}}}
 async pause(){await this.run(async()=>{const p='admin/restaurant';const s=await this.get<{version:string;settings:{isAcceptingOrders:boolean}}>(p+'/settings');const accepting=!s.settings.isAcceptingOrders;if(await this.edit({decision:{confirmLabel:accepting?'Resume Orders':'Pause Orders',icon:accepting?'check':'pause',severity:accepting?'normal':'warning'},title:accepting?'Resume online ordering?':'Pause online ordering?',note:'Existing orders are unchanged. Resuming still respects opening hours.',fields:accepting?[]:[{key:'reason',label:'Public closure message',length:500}],values:{},save:v=>this.write('PATCH',p+'/order-acceptance',{version:s.version,isAcceptingOrders:accepting,temporaryClosureMessage:accepting?null:v['reason']||null})}))this.ctx.load(true);});}
}
@Component({imports:[RouterLink,CurrencyPipe,AdminPageHeader,AdminStatusIndicator],styleUrl:'./order-workspace.scss',templateUrl:'./detail.html'})
export class OrderDetail extends OrderOps {private route=inject(ActivatedRoute);private notices=inject(OperatorNotifications);readonly data=signal<Detail|null>(null);readonly stages=stages;readonly payments=payments;readonly refunds=refundStates;private id='';private seq=0;
 constructor(){super();afterNextRender(()=>{const s=this.route.paramMap.subscribe(p=>{this.dialog.closeAll();this.id=p.get('id')||'';this.data.set(null);void this.load();});const t=merge(this.notices.invalidate,timer(30000,30000)).pipe(auditTime(400)).subscribe(()=>void this.load());this.destroy.onDestroy(()=>{s.unsubscribe();t.unsubscribe();});});}
 async load(){const n=++this.seq;try{const d=await this.get<Detail>('admin/orders/'+encodeURIComponent(this.id));if(n===this.seq&&this.active())this.data.set(d);}catch(e){if(n===this.seq){this.data.set(null);this.message.set(problem(e));}}}
 async action(action:string){const d=this.data();if(d)await this.run(async()=>{try{await this.command(d,action);}finally{await this.load();}});}
}

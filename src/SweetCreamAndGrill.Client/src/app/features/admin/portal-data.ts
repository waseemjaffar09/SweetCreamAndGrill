import {DestroyRef,Injectable,afterNextRender,inject,signal} from '@angular/core';
import {HttpClient,HttpContext} from '@angular/common/http';
import {takeUntilDestroyed} from '@angular/core/rxjs-interop';
import {merge,map} from 'rxjs';
import {CONFIG} from '../../core/config';
import {OrderEvent,Page,Profile,Registration,Role} from '../../core/models/contracts';
import {AuthState,SILENT} from '../../core/services/auth';
import {OrderSignalRService} from '../../core/services/order-signalr';
export interface Report {submitted:number;pending:number;accepted:number;preparing:number;readyForCollection:number;outForDelivery:number;completed:number;rejected:number;cancelled:number;awaitingPayment:number;delivery:number;collection:number;captured:number|null;cash:number|null;card:number|null;refunded:number|null;net:number|null;gross:number|null;average:number|null;currency:string;zone:string;from:string;through:string;days:{day:string;gross:number}[]|null}
export interface Recent {id:string;number:string|null;type:number;status:number;payment:number|null;total:number;currency:string;created:string}
interface Settings {isDeliveryEnabled:boolean;isCollectionEnabled:boolean;isScheduledOrderingEnabled:boolean;isOnlinePaymentEnabled:boolean;isCashPaymentEnabled:boolean;isAcceptingOrders:boolean}
@Injectable({providedIn:'root'})export class AdminApi {private http=inject(HttpClient);private api=inject(CONFIG).api;private opts={context:new HttpContext().set(SILENT,true),transferCache:false as const};
 report(admin:boolean,params:Record<string,string>){return this.http.get<Report>(this.api+'/admin/dashboard/'+(admin?'summary':'operations'),{...this.opts,params});}
 recent(){return this.http.get<Page<Recent>>(this.api+'/admin/orders',{...this.opts,params:{page:1,pageSize:10,sort:'CreatedAtUtc',descending:true}});}
 settings(){return this.http.get<{settings:Settings}>(this.api+'/admin/restaurant/settings',this.opts).pipe(map(x=>x.settings));}
 methods(){return this.http.get<number[]>(this.api+'/payments/methods',this.opts);}
 users(search:string,page:number){return this.http.get<Profile[]>(this.api+'/admin/users',{...this.opts,params:{search,page,size:20}});}
 staff(body:Registration){return this.http.post<Profile>(this.api+'/admin/users/staff',body,this.opts);}
 status(id:string,isActive:boolean){return this.http.patch<void>(`${this.api}/admin/users/${encodeURIComponent(id)}/status`,{isActive},this.opts);}
 roles(id:string,roles:Role[]){return this.http.put<void>(`${this.api}/admin/users/${encodeURIComponent(id)}/roles`,{roles},this.opts);}}
@Injectable()export class OperatorNotifications {private auth=inject(AuthState);readonly hub=inject(OrderSignalRService);readonly entries=signal<OrderEvent[]>([]);readonly unread=signal(0);readonly invalidate=merge(this.hub.notifications,this.hub.refreshRequired);constructor(){const destroy=inject(DestroyRef);afterNextRender(()=>{if(this.auth.canAccessAdmin())void this.hub.subscribeRestaurant().catch(()=>{});});this.hub.notifications.pipe(takeUntilDestroyed()).subscribe(e=>{if(!this.auth.canAccessAdmin())return;this.entries.update(rows=>[e,...rows].slice(0,30));this.unread.update(n=>n+1);});this.auth.ended.pipe(takeUntilDestroyed()).subscribe(()=>this.clear());destroy.onDestroy(()=>{this.clear();void this.hub.stop().catch(()=>{});});}clear(){this.entries.set([]);this.unread.set(0);}}

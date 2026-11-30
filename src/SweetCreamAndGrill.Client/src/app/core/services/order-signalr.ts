import { isPlatformBrowser } from '@angular/common';
import { HttpClient,HttpContext } from '@angular/common/http';
import { inject,Injectable,PLATFORM_ID,signal } from '@angular/core';
import { HubConnection,HubConnectionBuilder,HttpTransportType,LogLevel } from '@microsoft/signalr';
import { firstValueFrom,Subject } from 'rxjs';
import { CONFIG } from '../config';
import { events,OrderEvent } from '../models/contracts';
import { AuthService,AuthState,SILENT } from './auth';
@Injectable({providedIn:'root'})export class OrderSignalRService {
  private config=inject(CONFIG);private state=inject(AuthState);private auth=inject(AuthService);private http=inject(HttpClient);private browser=isPlatformBrowser(inject(PLATFORM_ID));
  readonly connectionState=signal<'stopped'|'connecting'|'connected'|'reconnecting'>('stopped');private received=new Subject<OrderEvent>();readonly notifications=this.received.asObservable();private refresh=new Subject<void>();readonly refreshRequired=this.refresh.asObservable();
  private connection?:HubConnection;private starting?:Promise<void>;private timer?:ReturnType<typeof setTimeout>;private attempts=0;private operations=false;private orders=new Set<string>();private seen=new Set<string>();
  constructor(){this.state.ended.subscribe(()=>void this.stop())}
  private async subscribe(id:string,c:HubConnection){const ticket=this.state.isAuthenticated()?null:(await firstValueFrom(this.http.post<{ticket:string}>(`${this.config.api}/orders/${id}/tracking-ticket`,{},{context:new HttpContext().set(SILENT,true)}))).ticket;await c.invoke('SubscribeToOrder',id,ticket)}
  private async restore(c:HubConnection){if(c!==this.connection)return;if(this.operations)await c.invoke('SubscribeToRestaurantOrders');for(const id of this.orders)await this.subscribe(id,c);if(c!==this.connection)return;this.connectionState.set('connected');this.refresh.next()}
  private async connect(){if(!this.browser)throw new Error('Browser connection required.');await this.auth.initialize();if(this.starting)return this.starting;if(this.connectionState()==='connected')return;
    if(!this.orders.size&&!this.operations)return;let c=this.connection;if(!c){const authenticated=this.state.isAuthenticated();c=new HubConnectionBuilder().withUrl(this.config.hub,{transport:HttpTransportType.LongPolling,withCredentials:true,accessTokenFactory:async()=>{if(!authenticated)return '';if(!this.state.token())throw new Error('Session ended');if(Date.parse(this.state.expiration()??'')<Date.now()+15000&&!await this.auth.refresh())throw new Error('Session expired');return this.state.token()??''}}).configureLogging(LogLevel.None).build();this.connection=c;
      for(const type of events)c.on(type,(event:OrderEvent)=>{if(this.seen.has(event.eventId))return;this.seen.add(event.eventId);if(this.seen.size>512)this.seen.delete(this.seen.values().next().value!);this.received.next(event)});
      c.onclose(()=>{if(this.connection===c)this.schedule()});}
    const active=c;this.connectionState.set('connecting');this.starting=(async()=>{try{await active.start();await this.restore(active);if(this.connection===active)this.attempts=0}catch(e){await active.stop();if(this.connection===active)this.schedule();throw e}finally{if(this.connection===active)this.starting=undefined}})();return this.starting;
  }
  private schedule(){if(this.timer)return;if(this.attempts>=4){this.connectionState.set('stopped');return}this.connectionState.set('reconnecting');this.timer=setTimeout(()=>{this.timer=undefined;void this.connect().catch(()=>{})},[1000,3000,6000,12000][this.attempts++])}
  async subscribeRestaurant(){await this.auth.initialize();if(!this.state.canAccessAdmin())throw new Error('Operator access required.');if(this.operations)return;this.operations=true;if(this.connectionState()==='connected')await this.connection!.invoke('SubscribeToRestaurantOrders');else await this.connect()}
  async subscribeOrder(id:string){if(!/^[a-f\d]{8}(?:-[a-f\d]{4}){3}-[a-f\d]{12}$/i.test(id))throw new Error('Invalid order ID');if(this.orders.has(id))return;this.orders.add(id);if(this.connectionState()==='connected')await this.subscribe(id,this.connection!);else await this.connect()}
  async unsubscribeOrder(id:string){this.orders.delete(id);if(!this.orders.size&&!this.operations){await this.stop();return;}if(this.connectionState()==='connected')await this.connection?.invoke('UnsubscribeFromOrder',id)}
  async stop(){const c=this.connection;this.connection=undefined;this.starting=undefined;clearTimeout(this.timer);this.timer=undefined;this.operations=false;this.orders.clear();this.seen.clear();this.attempts=0;this.connectionState.set('stopped');await c?.stop()}
}

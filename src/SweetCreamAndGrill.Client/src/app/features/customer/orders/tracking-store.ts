import {DestroyRef,Injectable,InjectionToken,inject,signal} from '@angular/core';
import {takeUntilDestroyed} from '@angular/core/rxjs-interop';
import {OrderSignalRService} from '../../../core/services/order-signalr';
import {CheckoutApi} from '../checkout/checkout-api';
import {Order,OrderState,terminal} from './order-models';

export const TRACKING_INTERVAL=new InjectionToken<number>('Order fallback interval',{factory:()=>20000});
@Injectable()
export class OrderTrackingStore {
  private api=inject(CheckoutApi);private hub=inject(OrderSignalRService);private interval=inject(TRACKING_INTERVAL);
  readonly order=signal<Order|null>(null);readonly status=signal<OrderState|null>(null);readonly synced=signal<Date|null>(null);
  readonly error=signal('');readonly loading=signal(false);readonly connection=this.hub.connectionState;
  private generation=0;private id='';private subscribed=false;private timer?:ReturnType<typeof setTimeout>;
  private flight?:Promise<void>;private dirty=false;private failures=0;private terminalChecks=0;
  constructor(){
    this.hub.notifications.pipe(takeUntilDestroyed()).subscribe(e=>{if(e.orderId?.toLowerCase()!==this.id||!this.order())return;
      const v=this.status()?.orderVersion;if(Number.isSafeInteger(e.orderVersion)&&Number.isSafeInteger(v)&&e.orderVersion<=v!)return;
      void this.sync();});
    this.hub.refreshRequired.pipe(takeUntilDestroyed()).subscribe(()=>{if(this.subscribed)void this.sync();});
    inject(DestroyRef).onDestroy(()=>this.close());
  }
  close(){const old=this.id,joined=this.subscribed;this.generation++;this.id='';this.subscribed=false;this.dirty=false;this.flight=undefined;clearTimeout(this.timer);this.order.set(null);this.status.set(null);this.error.set('');this.synced.set(null);this.loading.set(false);this.failures=0;this.terminalChecks=0;if(joined)void this.hub.unsubscribeOrder(old).catch(()=>{});}
  open(id:string){this.close();if(!/^[a-f\d]{8}(?:-[a-f\d]{4}){3}-[a-f\d]{12}$/i.test(id)){this.error.set('Order not available.');return Promise.resolve();}this.id=id.toLowerCase();return this.sync();}
  sync():Promise<void>{if(!this.id)return Promise.resolve();if(this.flight){this.dirty=true;return this.flight;}const g=this.generation;this.loading.set(true);
    this.flight=this.read(g).finally(()=>{if(g!==this.generation)return;this.flight=undefined;this.loading.set(false);if(this.dirty){this.dirty=false;void this.sync();}else this.schedule(g);});return this.flight;}
  private async read(g:number){try{const id=this.id;const order=this.order()??await this.api.order(id);if(g!==this.generation)return;const s=await this.api.status(id);if(g!==this.generation||s.orderId.toLowerCase()!==id)return;
    const old=this.status();if(old&&Number.isSafeInteger(s.orderVersion)&&s.orderVersion<old.orderVersion)return;
    this.order.set({...order,summary:{...order.summary,orderNumber:s.orderNumber,orderStatus:s.orderStatus,paymentStatus:s.paymentStatus},estimatedFulfillmentAtUtc:s.estimatedFulfillmentAtUtc,requestedFulfillmentAtUtc:s.requestedFulfillmentAtUtc,updatedAtUtc:s.updatedAtUtc});this.status.set(s);this.synced.set(new Date());this.error.set('');this.failures=0;
    if(!terminal(s.orderStatus)&&!this.subscribed){this.subscribed=true;void this.hub.subscribeOrder(id).catch(()=>{});}
    if(terminal(s.orderStatus)&&this.subscribed){this.subscribed=false;void this.hub.unsubscribeOrder(id).catch(()=>{});}
  }catch(e){if(g!==this.generation)return;if([401,403,404].includes(Number((e as {status?:number}).status))){this.close();this.error.set('This order is unavailable to this session. Sign in with the ordering account, use the original guest browser, or contact the restaurant.');}else{this.failures++;this.error.set('Unable to synchronize. Check your connection and refresh status.');}}}
  private schedule(g:number){clearTimeout(this.timer);const s=this.status();if(!s)return;const ended=terminal(s.orderStatus);if(ended&&(![1,2].includes(s.paymentStatus??0)||this.terminalChecks>=4))return;
    this.timer=setTimeout(()=>{if(g!==this.generation)return;if(document.hidden||(!ended&&this.connection()==='connected')){this.schedule(g);return;}if(ended)this.terminalChecks++;void this.sync();},this.interval*Math.min(8,2**this.failures));}
}

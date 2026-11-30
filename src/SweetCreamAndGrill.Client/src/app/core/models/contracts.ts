export type Role = 'Admin' | 'Staff' | 'Customer';
export interface Profile { id:string; firstName:string; lastName:string; email:string; phoneNumber?:string|null; roles:Role[]; isActive:boolean }
export interface Session { accessToken:string; expiresAtUtc:string; user:Profile }
export interface Registration { firstName:string; lastName:string; email:string; phoneNumber?:string; password:string; confirmPassword:string }
export interface Problem { type?:string; title?:string; status:number; detail:string; instance?:string; traceId?:string; correlationId?:string; errors:Record<string,string[]> }
export interface Page<T> { items:T[]; pageNumber:number; pageSize:number; totalCount:number; totalPages:number }
export interface Address {addressLine1:string;addressLine2:string|null;city:string;county:string|null;postcode:string;countryCode:string}
export interface Restaurant {id:string;name:string;slug:string;description:string|null;email:string|null;phoneNumber:string|null;address:Address|null;logoUrl:string|null;bannerImageUrl:string|null;isActive:boolean}
export interface Availability {restaurantId:string;isOpenNow:boolean;isAcceptingOrders:boolean;canOrderNow:boolean;isDeliveryAvailable:boolean;isCollectionAvailable:boolean;isScheduledOrderingAvailable:boolean;currentLocalTime:string;timeZoneId:string;nextOpeningAtUtc:string|null;currentClosingAtUtc:string|null;estimatedPreparationMinutes:number;minimumOrderAmount:number;availabilityReason:string;customerMessage:string}
interface Interval {openingTime:string|null;closingTime:string|null;isClosed:boolean}
export interface Schedule {weekly:(Interval & {dayOfWeek:number})[];special:(Interval & {id:string;date:string;description:string|null})[]}
export const events = ['NewOrderReceived','OrderStatusChanged','OrderPaymentStatusChanged','OrderCancelled','OrderRejected'] as const;
export interface OrderEvent {eventId:string;eventType:typeof events[number];orderId:string;orderNumber:string|null;orderStatus:number;orderVersion:number;occurredAtUtc:string;message:string|null}

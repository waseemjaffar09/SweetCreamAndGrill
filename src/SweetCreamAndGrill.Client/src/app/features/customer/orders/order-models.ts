import {Address} from '../../../core/models/contracts';

export interface OrderSummary {
  orderId:string; orderNumber:string|null; orderStatus:number; orderType:number;
  paymentStatus:number|null; totalAmount:number; currencyCode:string; createdAtUtc:string;
}
export interface Order {
  summary:OrderSummary; paymentMethod:number|null; estimatedFulfillmentAtUtc:string|null;
  requestedFulfillmentAtUtc:string|null; updatedAtUtc:string; deliveryAddress:Address|null;
  restaurant:{name:string;phone:string|null;email:string|null;collectionAddress:Address|null}|null;
  subtotal:number; discountAmount:number; deliveryCharge:number; promotion:string|null; coupon:string|null;
  items:{productName:string;variantName:string|null;quantity:number;unitPrice:number;totalPrice:number;specialInstructions:string|null;
    modifiers:{group:string;option:string;additionalPrice:number;quantity:number}[]}[];
}
export interface OrderState extends Pick<OrderSummary,'orderId'|'orderNumber'|'orderStatus'|'orderType'|'paymentStatus'|'createdAtUtc'> {
  requestedFulfillmentAtUtc:string|null;estimatedFulfillmentAtUtc:string|null;updatedAtUtc:string;message:string;orderVersion:number;
}
export const stages=['Unknown','Draft','Order received','Accepted','Preparing','Ready for collection','Out for delivery','Completed','Cancelled','Rejected','Awaiting payment'];
export const payments=['Not reported','Pending','Processing','Paid','Failed','Cancelled','Partially refunded','Refunded'];
export const terminal=(status:number)=>[7,8,9].includes(status);
export function localStamp(value:string|null,zone:string|undefined){if(!value)return 'Not supplied';try{return new Intl.DateTimeFormat('en-GB',{dateStyle:'medium',timeStyle:'short',timeZone:zone||'UTC'}).format(new Date(value))+' ('+(zone||'UTC')+')';}catch{return value;}}

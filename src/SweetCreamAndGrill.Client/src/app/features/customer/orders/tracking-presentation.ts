import {OrderSummary,stages} from './order-models';

export function statusCopy(order: Pick<OrderSummary,'orderStatus'|'orderType'>){
  switch(order.orderStatus){
    case 1:return 'This order is still a draft.';
    case 2:return 'Your order has been received and is awaiting restaurant acceptance.';
    case 3:return 'The restaurant has accepted your order.';
    case 4:return 'The kitchen is preparing your food.';
    case 5:return 'Your order is ready to collect at the restaurant.';
    case 6:return 'Your order is on its way to your delivery address.';
    case 7:return order.orderType===2?'Your delivery is complete.':'Your order has been collected.';
    case 8:return 'This order has been cancelled. See payment details for its payment or refund status.';
    case 9:return 'The restaurant could not accept this order. See payment details below.';
    case 10:return 'Payment has not been confirmed. Check the payment section for your next step.';
    default:return 'The order status is not available.';
  }
}
export function heading(code:number){return code>=2&&code<=7?'Thank you for your order':stages[code]??'Your order';}
export function orderTone(code:number){return code===8||code===9?'negative':code===10||code===2?'waiting':code===7?'positive':'neutral';}
export function paymentTone(code:number|null){return code===3?'positive':code===4||code===5?'negative':code===1||code===2?'waiting':'neutral';}
export function displayTime(value:string|Date|null,zone:string){if(!value)return 'Not supplied';const date=new Date(value);if(!Number.isFinite(date.getTime()))return 'Time unavailable';try{return new Intl.DateTimeFormat('en-GB',{timeZone:zone,dateStyle:'medium',timeStyle:'short'}).format(date);}catch{return 'Time unavailable';}}

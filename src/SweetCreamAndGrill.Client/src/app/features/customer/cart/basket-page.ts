import {Component,inject,input,viewChild} from '@angular/core';
import {ReactiveFormsModule,FormControl} from '@angular/forms';
import {Router,RouterLink} from '@angular/router';
import {MatDialog} from '@angular/material/dialog';
import {confirmItemRemoval} from './basket-decisions';
import {LucideArrowLeft,LucideArrowRight,LucideMinus,LucidePlus,LucideTrash2,LucidePencil,LucideShoppingBasket,LucideTag} from '@lucide/angular';
import {AuthState} from '../../../core/services/auth';
import {Basket,Line} from '../../../core/models/basket';
import {CartStore} from '../../../core/services/cart';
import {askConfirmation,Price} from '../../../shared/components/feedback';
import {ProductImage} from '../menu/product-presentation';
import {openCustomization} from '../menu/customization';
import {FulfillmentEditor} from './fulfillment';
@Component({selector:'scg-coupon',imports:[ReactiveFormsModule,LucideTag],template:`<h3><svg lucideTag aria-hidden="true"></svg> Have a promo code?</h3>@if(cart.current()?.appliedCoupon;as code){<p>Applied: <strong>{{code}}</strong></p><button class="btn outline" [disabled]="cart.busy()" (click)="cart.coupon(null)">Remove code</button>}@else{<form (submit)="$event.preventDefault();apply()"><label class="sr" for="basket-code">Promotional code</label><input id="basket-code" placeholder="Enter promo code" [formControl]="code" maxlength="50"><button class="btn secondary" [disabled]="!code.value.trim()||cart.busy()">Apply</button></form>}`,styles:[`:host{display:grid;gap:8px;padding-block:12px;border-block:1px solid var(--scg-border)}h3{display:flex;align-items:center;gap:8px;margin:0;font-size:16px}svg{width:18px}form{display:flex;gap:12px;flex-wrap:wrap}input{min-width:0;flex:1 1 120px;padding:8px 12px;border:1px solid var(--scg-muted);border-radius:8px;min-height:44px}input:focus-visible{outline:2px solid var(--scg-focus);outline-offset:-1px}.sr{position:absolute;width:1px;height:1px;clip-path:inset(50%);overflow:hidden}`]})
export class CouponInput {readonly cart=inject(CartStore);readonly code=new FormControl('',{nonNullable:true});async apply(){if(await this.cart.coupon(this.code.value.trim()))this.code.reset();}}
@Component({selector:'scg-free-delivery',imports:[Price],template:`@let b=basket();@if(b.orderType===2 && b.isWithinDeliveryArea && b.deliveryCharge!==null && b.freeDeliveryThreshold!==null && b.remainingAmountForFreeDelivery!==null){<small>Free delivery from <scg-price [amount]="b.freeDeliveryThreshold" [currency]="b.currencyCode"/> · Qualifying subtotal <scg-price [amount]="b.currentQualifyingSubtotal" [currency]="b.currencyCode"/></small>@if(b.freeDeliveryThreshold>0){<progress aria-label="Free delivery progress" [value]="b.freeDeliveryThreshold-b.remainingAmountForFreeDelivery" [max]="b.freeDeliveryThreshold"></progress>}<small>@if(b.isFreeDeliveryApplied){Free delivery applied}@else{<scg-price [amount]="b.remainingAmountForFreeDelivery" [currency]="b.currencyCode"/> to go}</small>}`,styles:['small,progress{display:block}progress{max-width:100%;accent-color:var(--scg-primary)}:host:empty{display:none}']})
export class FreeDelivery {basket=input.required<Basket>();}
@Component({imports:[RouterLink,Price,ProductImage,CouponInput,FreeDelivery,FulfillmentEditor,LucideArrowLeft,LucideArrowRight,LucideMinus,LucidePlus,LucidePencil,LucideTrash2,LucideShoppingBasket],styleUrl:'./basket-page.scss',templateUrl:'./basket-page.html'})
export class BasketPage {
 readonly cart=inject(CartStore);readonly session=inject(AuthState);readonly editor=viewChild(FulfillmentEditor);private dialog=inject(MatDialog);private router=inject(Router);
 payable(b:Basket){return !!b.orderType&&b.total!==null&&(b.orderType!==2||b.deliveryCharge!==null);}
 blocked(b:Basket){return this.cart.busy()||this.cart.loading()||this.editor()?.busy()||this.editor()?.pendingDraft()||!this.payable(b)||!b.canProceedToCheckout||b.hasPriceChanges;}
 edit(line:Line,b:Basket){openCustomization(this.dialog,{productId:line.productId,name:line.productName||'Basket item',line,version:b.concurrencyVersion});}
 remove(line:Line){return confirmItemRemoval(this.dialog,this.cart,line);}
 async clear(b:Basket){if(!this.cart.busy()&&await askConfirmation(this.dialog,{title:'Clear basket?',message:'Remove all items and their customizations from this basket?',cancelLabel:'Keep Items',confirmLabel:'Clear Basket',icon:'trash',severity:'danger'})&&this.cart.current()===b&&!this.cart.busy())await this.cart.clear();}
 async next(){const current=this.cart.current();if(!current||this.blocked(current))return;const b=await this.cart.validate();if(b&&!this.blocked(b))await this.router.navigateByUrl('/checkout');}
}

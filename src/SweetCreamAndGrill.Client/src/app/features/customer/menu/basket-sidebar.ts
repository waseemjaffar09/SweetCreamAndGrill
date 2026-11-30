import {Component,inject} from '@angular/core';
import {RouterLink} from '@angular/router';
import {LucideShoppingBasket,LucideArrowRight,LucideMinus,LucidePlus,LucideTrash2,LucidePencil} from '@lucide/angular';
import {MatDialog} from '@angular/material/dialog';
import {CartStore} from '../../../core/services/cart';
import {AuthState} from '../../../core/services/auth';
import {Line} from '../../../core/models/basket';
import {Price} from '../../../shared/components/feedback';
import {ProductImage} from './product-presentation';
import {openCustomization} from './customization';
import {confirmItemRemoval} from '../cart/basket-decisions';

@Component({selector:'scg-basket-sidebar',imports:[RouterLink,Price,ProductImage,LucideShoppingBasket,LucideArrowRight,LucideMinus,LucidePlus,LucideTrash2,LucidePencil],templateUrl:'./basket-sidebar.html',styleUrl:'./basket-sidebar.scss'})
export class BasketSidebar {
  remove(line:Line){return confirmItemRemoval(this.dialog,this.cart,line);}
  readonly cart=inject(CartStore);readonly session=inject(AuthState);private dialog=inject(MatDialog);
  edit(line:Line){const b=this.cart.current();if(b&&!this.cart.busy())openCustomization(this.dialog,{productId:line.productId,name:line.productName||'Basket item',line,version:b.concurrencyVersion});}
}

import {MatDialog} from '@angular/material/dialog';
import {Line} from '../../../core/models/basket';
import {CartStore} from '../../../core/services/cart';
import {askConfirmation} from '../../../shared/components/feedback';

export async function confirmItemRemoval(dialog:MatDialog,cart:CartStore,line:Line){
  const basket=cart.current();
  if(!basket||cart.busy()||!basket.items.includes(line))return;
  const remove=await askConfirmation(dialog,{title:'Remove item?',message:`Remove ${line.productName||'this item'} from your basket?`,confirmLabel:'Remove Item',icon:'trash',severity:'danger'});
  if(remove&&cart.current()===basket&&!cart.busy())await cart.remove(line.cartItemId);
}

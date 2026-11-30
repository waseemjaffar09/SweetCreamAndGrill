import {Component,computed,DestroyRef,ElementRef,inject,signal} from '@angular/core';
import {MAT_DIALOG_DATA,MatDialog,MatDialogModule,MatDialogRef} from '@angular/material/dialog';
import {takeUntilDestroyed} from '@angular/core/rxjs-interop';
import {firstValueFrom,Subject,startWith,switchMap,of,catchError} from 'rxjs';
import {CartStore,statusOf} from '../../../core/services/cart';
import {Line,ItemInput,Quote} from '../../../core/models/basket';
import {Problem} from '../../../core/models/contracts';
import {Notifications} from '../../../core/services/feedback';
import {RestaurantContext} from '../../../core/services/restaurant';
import {Price} from '../../../shared/components/feedback';
import {Details,Group,MenuApi,Warning,availability} from './menu-api';
import {ModifierGroup} from './modifier-group';
import {ProductImage,AllergenInfo} from './product-presentation';
export interface CustomizationData {productId:string;name:string;line?:Line;version?:string}
export function openCustomization(dialog:MatDialog,data:CustomizationData){if(!dialog.getDialogById('customize-product'))dialog.open(Customization,{id:'customize-product',data,width:'40rem',maxWidth:'98vw',maxHeight:'96dvh',ariaLabel:data.name});}
const pennies=(v:number)=>Math.round(v*100);
@Component({imports:[MatDialogModule,Price,ModifierGroup,ProductImage,AllergenInfo],templateUrl:'./customization.html',styleUrl:'./customization.scss'})
export class Customization {
 readonly data=inject<CustomizationData>(MAT_DIALOG_DATA);readonly cart=inject(CartStore);readonly restaurant=inject(RestaurantContext);private owner=this.cart.owner();private api=inject(MenuApi);private ref=inject(MatDialogRef<Customization>);private notices=inject(Notifications);private element=inject(ElementRef<HTMLElement>);private destroy=inject(DestroyRef);
 readonly status=availability;readonly detail=signal<Details|null>(null);readonly loading=signal(true);readonly saving=signal(false);readonly message=signal('');readonly serverErrors=signal<Record<string,string[]>>({});readonly review=signal<Quote|null>(null);readonly attempted=signal(false);readonly uncertain=signal(false);
 readonly variant=signal<string|null>(null);readonly choices=signal<Record<string,string[]>>({});readonly quantity=signal(1);readonly instructions=signal('');readonly maxQuantity=99;readonly maxNotes=1000;private reload=new Subject<void>();
 readonly selected=computed(()=>this.detail()?.modifierGroups.flatMap(g=>g.options.filter(o=>this.choices()[g.modifierGroupId]?.includes(o.modifierOptionId)))??[]);
 readonly unitBase=computed(()=>{const d=this.detail();return d?.product.hasVariants?d.variants.find(v=>v.id===this.variant()&&v.isAvailable)?.price??null:d?.product.basePrice??null;});
 readonly extras=computed(()=>this.selected().reduce((sum,o)=>sum+pennies(o.additionalPrice),0));readonly estimated=computed(()=>{const base=this.unitBase();return base===null?null:(pennies(base)+this.extras())*this.quantity()/100;});
 readonly warnings=computed(()=>{const known=new Map<string,Warning>();for(const w of [...this.detail()?.allergens??[],...this.selected().flatMap(o=>o.allergens)])if(!known.has(w.allergenId)||!w.mayContain)known.set(w.allergenId,w);return [...known.values()];});
 readonly incomplete=computed(()=>!this.detail()?.allergens.length||this.selected().some(o=>!o.allergens.length));
 readonly invalid=computed(()=>{const d=this.detail();const errors:Record<string,string>={};if(!d)return errors;
 if(d.product.hasVariants&&!d.variants.some(v=>v.isAvailable&&v.id===this.variant()))errors['variant']='Choose an available size.';
 for(const g of d.modifierGroups){const ids=this.choices()[g.modifierGroupId]??[];if(ids.some(id=>!g.options.some(o=>o.modifierOptionId===id&&o.isAvailable)))errors[g.modifierGroupId]='An earlier choice is no longer available. Review or clear this group.';else if(ids.length<g.minimumSelections||ids.length>g.maximumSelections)errors[g.modifierGroupId]=`Choose ${g.minimumSelections}–${g.maximumSelections} options for ${g.name}.`;}
 if(Object.keys(this.choices()).some(k=>this.choices()[k].length&&!d.modifierGroups.some(g=>g.modifierGroupId===k)))errors['obsolete']='An earlier group is no longer offered. Remove obsolete choices to continue.';
 if(this.quantity()<1||this.quantity()>this.maxQuantity)errors['quantity']='Choose a valid quantity.';if(this.instructions().length>this.maxNotes)errors['notes']='Instructions are too long.';return errors;});
 constructor(){this.reload.pipe(startWith(undefined),switchMap(()=>this.api.details(this.data.productId).pipe(catchError(()=>of(null)))),takeUntilDestroyed()).subscribe(d=>{this.detail.set(d);this.loading.set(false);if(!d)return;
 const line=this.data.line;this.variant.set(line?line.productVariantId:d.variants.find(v=>v.isDefault&&v.isAvailable)?.id??null);this.quantity.set(line?.quantity??1);this.instructions.set(line?.specialInstructions??'');const choices:Record<string,string[]>={};if(line){for(const s of line.selections)choices[s.modifierGroupId]=[...s.selectedModifierOptionIds];}else for(const g of d.modifierGroups){const defaults=g.options.filter(o=>o.isDefault&&o.isAvailable).map(o=>o.modifierOptionId);choices[g.modifierGroupId]=defaults.length>=g.minimumSelections&&defaults.length<=g.maximumSelections?defaults:[];}this.choices.set(choices);});}
 retry(){this.loading.set(true);this.reload.next();} changed(){this.review.set(null);this.message.set('');this.serverErrors.set({});} choose(g:Group,ids:string[]){this.changed();this.choices.update(c=>({...c,[g.modifierGroupId]:ids}));} clearObsolete(){this.changed();this.choices.update(c=>Object.fromEntries(Object.entries(c).filter(([id])=>this.detail()?.modifierGroups.some(g=>g.modifierGroupId===id))));}
 issue(g:Group){return this.serverErrors()[`selectedModifierGroups.${g.modifierGroupId}`]?.join(' ')||(this.attempted()?this.invalid()[g.modifierGroupId]:'')||'';}
 private focus(id:string){const host:HTMLElement=this.element.nativeElement;host.querySelector<HTMLElement>(`[data-section="${CSS.escape(id)}"]`)?.focus();}
 async submit(){const d=this.detail();if(!d?.product.isOrderable||this.saving()||this.uncertain())return;this.attempted.set(true);const first=Object.entries(this.invalid())[0];if(first){this.message.set(first[1]);this.focus(first[0]);return;}
 const body:ItemInput={productId:d.product.productId,productVariantId:this.variant(),quantity:this.quantity(),specialInstructions:this.instructions().trim()||null,selectedModifierGroups:Object.entries(this.choices()).filter(([,ids])=>ids.length).map(([modifierGroupId,selectedModifierOptionIds])=>({modifierGroupId,selectedModifierOptionIds}))};
 this.saving.set(true);this.ref.disableClose=true;this.serverErrors.set({});this.message.set('');let writing=false;
 try{const quote=await firstValueFrom(this.api.validate(body));if(this.destroy.destroyed)return;
 const previous=this.review();if(pennies(quote.lineTotal)!==pennies(previous?.lineTotal??this.estimated()??0)||pennies(quote.baseUnitPrice)!==pennies(previous?.baseUnitPrice??this.unitBase()??0)||pennies(quote.modifierTotalPerUnit)!==(previous?pennies(previous.modifierTotalPerUnit):this.extras())){this.review.set(quote);this.message.set('The restaurant price changed. Review the updated total and confirm.');return;}
 writing=true;await this.cart.save(body,this.owner,this.data.line?{id:this.data.line.cartItemId,version:this.data.version??''}:undefined);this.notices.show('success',this.data.line?'Basket item updated.':'Added to your basket.');this.ref.close(true);
 }catch(e){const status=statusOf(e);const errors=(e as Partial<Problem>|null)?.errors??{};this.serverErrors.set(errors);const field=Object.keys(errors)[0];if(field)this.focus(field.replace('selectedModifierGroups.','').replace('productVariantId','variant').replace('specialInstructions','notes'));
 if(writing&&(status<=0||status>=500||status===409)){this.uncertain.set(true);this.message.set('Basket state may have changed. Close this dialog and review the refreshed basket before trying again.');}else this.message.set(Object.values(errors).flat().join(' ')||(status===401?'Sign in again before changing your basket.':'Could not save this selection. Review availability and try again.'));
 }finally{this.saving.set(false);this.ref.disableClose=false;}}
}

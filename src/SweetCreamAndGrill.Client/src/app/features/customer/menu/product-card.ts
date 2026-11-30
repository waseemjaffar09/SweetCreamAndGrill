import { Component, computed, inject, input } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { Price } from '../../../shared/components/feedback';
import { Summary, availability } from './menu-api';
import { openCustomization } from './customization';
import { ProductImage } from './product-presentation';

@Component({selector:'scg-product-card',imports:[Price,ProductImage],styleUrl:'./product-card.scss',template:`
<article class="card product" [class.featured]="featured()">
  <scg-product-image [src]="src()" [alt]="p().primaryImageAltText||p().name"/>
  <div class="copy"><h3>{{p().name}}</h3>@if(p().description){<p class="muted description">{{p().description}}</p>}
    @if(!p().isCurrentlyAvailable){<small class="warning">{{status(p())}}</small>}
    <div class="action-row"><div class="price">@if(p().hasVariants && p().minimumPrice===null){No available sizes} @else {@if(p().hasVariants && p().minimumPrice!==p().maximumPrice){From }<scg-price [amount]="p().minimumPrice??p().basePrice" [currency]="p().currencyCode"/>}</div>
    <button class="btn" (click)="open()" [attr.aria-label]="(p().isOrderable?'Customize ':'View details for ')+p().name">{{p().isOrderable?'Customize':'Details'}}</button></div>
  </div>
</article>`})
export class ProductCard {readonly p=input.required<Summary>();readonly featured=input(false);readonly status=availability;readonly src=computed(()=>this.featured()?this.p().primaryImageUrl??this.p().thumbnailUrl:this.p().thumbnailUrl??this.p().primaryImageUrl);private dialog=inject(MatDialog);open(){openCustomization(this.dialog,{productId:this.p().productId,name:this.p().name});}}

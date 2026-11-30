import { DOCUMENT } from '@angular/common';
import { inject,Injectable } from '@angular/core';
import { Meta,Title } from '@angular/platform-browser';
import { RouterStateSnapshot,TitleStrategy } from '@angular/router';
import { CONFIG } from '../config';
@Injectable()export class PageTitles extends TitleStrategy {
  private title=inject(Title);private meta=inject(Meta);private config=inject(CONFIG);private doc=inject(DOCUMENT);
  override updateTitle(state:RouterStateSnapshot){let node=state.root;let privatePage=false;while(node.firstChild){node=node.firstChild;privatePage||=!!node.data['private']}const name=this.buildTitle(state);const title=name?`${name} | ${this.config.name}`:this.config.name;this.title.setTitle(title);const description=String(node.data['description']??'Sweet Cream & Grill online ordering.');this.meta.updateTag({name:'description',content:description});this.meta.updateTag({name:'robots',content:privatePage?'noindex,nofollow':'index,follow'});this.meta.updateTag({property:'og:title',content:title});this.meta.updateTag({property:'og:description',content:description});this.meta.updateTag({property:'og:type',content:'website'});this.doc.querySelector('link[rel="canonical"]')?.remove();if(!privatePage&&this.config.canonicalOrigin){const link=this.doc.createElement('link');link.rel='canonical';link.href=new URL(state.url.split(/[?#]/)[0],this.config.canonicalOrigin).href;this.doc.head.append(link)}}
}
